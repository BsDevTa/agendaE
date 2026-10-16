using System.Reflection;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Aplicacao.Servicos;
using AgendaE.Dominio.Entidades;
using AgendaE.Api.Controllers;

namespace AgendaE.TestesUnitarios;

public sealed class AgendaClienteServiceTests
{
    [Fact]
    public async Task SemClienteVinculado_NaoListaAgendamentos()
    {
        var contexto = new ContextoFake(Guid.NewGuid(), Guid.NewGuid());
        var repoCliente = Mock<IClienteRepository>((method, _) => method.Name == nameof(IClienteRepository.ObterPorUsuarioAsync)
            ? Task.FromResult<Cliente?>(null)
            : throw new NotSupportedException());
        var repoAgendamento = Mock<IAgendamentoRepository>((_, _) => throw new Xunit.Sdk.XunitException("Não deveria consultar agendamentos sem cliente vinculado."));
        var service = CriarService(contexto, repoCliente, repoAgendamento);

        Assert.Null(await service.ListarAgendamentosAsync());
    }

    [Fact]
    public async Task CancelamentoDeOutroCliente_NaoEncontraOuAlteraAgendamento()
    {
        var usuarioId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var cliente = new Cliente(tenantId, "Cliente autenticado");
        cliente.VincularUsuario(usuarioId);
        Guid? clienteConsultado = null;
        var repoCliente = Mock<IClienteRepository>((method, args) => method.Name == nameof(IClienteRepository.ObterPorUsuarioAsync)
            ? Task.FromResult<Cliente?>(cliente)
            : throw new NotSupportedException());
        var repoAgendamento = Mock<IAgendamentoRepository>((method, args) =>
        {
            if (method.Name == nameof(IAgendamentoRepository.ObterPorIdEClienteAsync))
            {
                clienteConsultado = (Guid)args![1]!;
                return Task.FromResult<Agendamento?>(null);
            }
            if (method.Name == nameof(IAgendamentoRepository.SalvarAsync))
                throw new Xunit.Sdk.XunitException("Não pode salvar quando a consulta de propriedade não encontrou o agendamento.");
            throw new NotSupportedException();
        });
        var service = CriarService(new ContextoFake(tenantId, usuarioId), repoCliente, repoAgendamento);

        Assert.Null(await service.CancelarAsync(Guid.NewGuid()));
        Assert.Equal(cliente.Id, clienteConsultado);
    }

    [Fact]
    public async Task CancelamentoRespeitaTransicaoDeEstadoDoDominio()
    {
        var usuarioId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var cliente = new Cliente(tenantId, "Cliente autenticado");
        cliente.VincularUsuario(usuarioId);
        var item = new Agendamento(tenantId, Guid.NewGuid(), Guid.NewGuid(), cliente.Id, Guid.NewGuid(),
            DateTimeOffset.UtcNow.AddDays(1), DateTimeOffset.UtcNow.AddDays(1).AddHours(1));
        item.Cancelar();
        var repoCliente = Mock<IClienteRepository>((method, _) => method.Name == nameof(IClienteRepository.ObterPorUsuarioAsync)
            ? Task.FromResult<Cliente?>(cliente)
            : throw new NotSupportedException());
        var repoAgendamento = Mock<IAgendamentoRepository>((method, _) => method.Name switch
        {
            nameof(IAgendamentoRepository.ObterPorIdEClienteAsync) => Task.FromResult<Agendamento?>(item),
            nameof(IAgendamentoRepository.SalvarAsync) => throw new Xunit.Sdk.XunitException("Estado inválido não deve ser salvo."),
            _ => throw new NotSupportedException()
        });
        var service = CriarService(new ContextoFake(tenantId, usuarioId), repoCliente, repoAgendamento);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CancelarAsync(item.Id));
    }

    [Fact]
    public void ContratoDeCriacaoNaoAceitaClienteOuTenantDoCliente()
    {
        var propriedades = typeof(CriarAgendamentoClienteRequest).GetProperties().Select(x => x.Name).ToHashSet();
        Assert.DoesNotContain("ClienteId", propriedades);
        Assert.DoesNotContain("TenantId", propriedades);
    }

    private static AgendaClienteService CriarService(ITenantContext contexto, IClienteRepository clientes, IAgendamentoRepository agendamentos) =>
        new(contexto, clientes,
            Mock<IServicoRepository>((_, _) => throw new NotSupportedException()),
            Mock<IUnidadeRepository>((_, _) => throw new NotSupportedException()),
            Mock<IProfissionalRepository>((_, _) => throw new NotSupportedException()),
            Mock<IProfissionalUnidadeRepository>((_, _) => throw new NotSupportedException()),
            Mock<IDisponibilidadeProfissionalRepository>((_, _) => throw new NotSupportedException()),
            Mock<IDisponibilidadeAgenda>((_, _) => throw new NotSupportedException()),
            agendamentos,
            Mock<IAgendamentoService>((_, _) => throw new NotSupportedException()),
            Mock<ITenantConfiguracaoRepository>((_, _) => throw new NotSupportedException()));

    private static T Mock<T>(Func<MethodInfo, object?[], object?> handler) where T : class
    {
        var proxy = DispatchProxy.Create<T, CallbackProxy<T>>();
        ((CallbackProxy<T>)(object)proxy).Handler = handler;
        return proxy;
    }

    public class CallbackProxy<T> : DispatchProxy where T : class
    {
        public Func<MethodInfo, object?[], object?> Handler { get; set; } = null!;
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => Handler(targetMethod!, args ?? []);
    }

    private sealed class ContextoFake(Guid tenantId, Guid usuarioId) : ITenantContext
    {
        public Guid? TenantId => tenantId;
        public Guid? UsuarioId => usuarioId;
        public Guid? UnidadeId => null;
        public bool EstaAutenticado => true;
    }
}
