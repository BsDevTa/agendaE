using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Aplicacao.Servicos;
using AgendaE.Dominio.Entidades;

namespace AgendaE.TestesUnitarios;

public sealed class ReservaAgendamentoServiceTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid UnidadeId = Guid.NewGuid();
    private static readonly Guid ProfissionalId = Guid.NewGuid();
    private static readonly Guid ClienteId = Guid.NewGuid();
    private static readonly DateTimeOffset Inicio = new(2026, 3, 4, 9, 0, 0, TimeSpan.FromHours(-3));

    [Fact]
    public async Task Reservar_CalculaFimUsandoDuracaoDoServicoAntesDeVerificarConflito()
    {
        var servico = CriarServico(duracaoMinutos: 45);
        var agendamentos = new AgendamentoRepositorioFake();
        var disponibilidade = new DisponibilidadeFake(new(true));
        var casoDeUso = CriarCasoDeUso(servico, agendamentos, disponibilidade);

        await casoDeUso.ReservarAsync(UnidadeId, ProfissionalId, ClienteId, servico.Id, Inicio);

        Assert.Equal(Inicio.AddMinutes(45), disponibilidade.FimConsultado);
    }

    [Fact]
    public async Task Reservar_RejeitaServicoInexistente()
    {
        var agendamentos = new AgendamentoRepositorioFake();
        var casoDeUso = CriarCasoDeUso(null, agendamentos);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            casoDeUso.ReservarAsync(UnidadeId, ProfissionalId, ClienteId, Guid.NewGuid(), Inicio));
        Assert.Empty(agendamentos.Adicionados);
    }

    [Fact]
    public async Task Reservar_RejeitaServicoInativo()
    {
        var servico = CriarServico(duracaoMinutos: 30);
        typeof(Servico).GetProperty(nameof(Servico.Ativo))!.SetValue(servico, false);
        var agendamentos = new AgendamentoRepositorioFake();
        var casoDeUso = CriarCasoDeUso(servico, agendamentos);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            casoDeUso.ReservarAsync(UnidadeId, ProfissionalId, ClienteId, servico.Id, Inicio));
        Assert.Empty(agendamentos.Adicionados);
    }

    [Fact]
    public async Task Reservar_RejeitaServicoDeOutroTenant()
    {
        var servicoDeOutroTenant = CriarServico(Guid.NewGuid(), duracaoMinutos: 30);
        var agendamentos = new AgendamentoRepositorioFake();
        var casoDeUso = CriarCasoDeUso(servicoDeOutroTenant, agendamentos);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            casoDeUso.ReservarAsync(UnidadeId, ProfissionalId, ClienteId, servicoDeOutroTenant.Id, Inicio));
        Assert.Empty(agendamentos.Adicionados);
    }

    [Fact]
    public async Task Reservar_DetectaConflitoComFimCalculadoPeloServico()
    {
        var servico = CriarServico(duracaoMinutos: 60);
        var agendamentos = new AgendamentoRepositorioFake();
        var disponibilidade = new DisponibilidadeFake(new(false, MotivoIndisponibilidadeAgenda.Conflito));
        var casoDeUso = CriarCasoDeUso(servico, agendamentos, disponibilidade);

        await Assert.ThrowsAsync<HorarioIndisponivelException>(() =>
            casoDeUso.ReservarAsync(UnidadeId, ProfissionalId, ClienteId, servico.Id, Inicio));

        Assert.Equal(Inicio.AddMinutes(60), disponibilidade.FimConsultado);
        Assert.Empty(agendamentos.Adicionados);
    }

    [Theory]
    [InlineData(MotivoIndisponibilidadeAgenda.ForaDoHorarioDaUnidade)]
    [InlineData(MotivoIndisponibilidadeAgenda.ProfissionalIndisponivel)]
    [InlineData(MotivoIndisponibilidadeAgenda.Bloqueio)]
    [InlineData(MotivoIndisponibilidadeAgenda.IndisponibilidadeProfissional)]
    public async Task Reservar_RejeitaIntervaloIndisponivel(MotivoIndisponibilidadeAgenda motivo)
    {
        var servico = CriarServico(duracaoMinutos: 30);
        var agendamentos = new AgendamentoRepositorioFake();
        var casoDeUso = CriarCasoDeUso(servico, agendamentos, new DisponibilidadeFake(new(false, motivo)));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            casoDeUso.ReservarAsync(UnidadeId, ProfissionalId, ClienteId, servico.Id, Inicio));

        Assert.Empty(agendamentos.Adicionados);
        Assert.False(agendamentos.Salvo);
    }

    [Fact]
    public async Task Reservar_PersisteAgendamentoValidoComFimCalculado()
    {
        var servico = CriarServico(duracaoMinutos: 30);
        var agendamentos = new AgendamentoRepositorioFake();
        var casoDeUso = CriarCasoDeUso(servico, agendamentos);

        var id = await casoDeUso.ReservarAsync(UnidadeId, ProfissionalId, ClienteId, servico.Id, Inicio);

        var salvo = Assert.Single(agendamentos.Adicionados);
        Assert.Equal(id, salvo.Id);
        Assert.Equal(TenantId, salvo.TenantId);
        Assert.Equal(UnidadeId, salvo.UnidadeId);
        Assert.Equal(ProfissionalId, salvo.ProfissionalId);
        Assert.Equal(ClienteId, salvo.ClienteId);
        Assert.Equal(servico.Id, salvo.ServicoId);
        Assert.Equal(Inicio, salvo.Inicio);
        Assert.Equal(Inicio.AddMinutes(30), salvo.Fim);
        Assert.True(agendamentos.Salvo);
    }

    private static Servico CriarServico(int duracaoMinutos) => CriarServico(TenantId, duracaoMinutos);

    private static Servico CriarServico(Guid tenantId, int duracaoMinutos) =>
        new(tenantId, "Atendimento", duracaoMinutos, 25m);

    private static ReservaAgendamentoService CriarCasoDeUso(
        Servico? servico,
        AgendamentoRepositorioFake agendamentos,
        DisponibilidadeFake? disponibilidade = null) =>
        new(new TenantContextFake(), new ServicoRepositorioFake(servico), disponibilidade ?? new DisponibilidadeFake(new(true)), agendamentos);

    private sealed class TenantContextFake : ITenantContext
    {
        public Guid? TenantId => ReservaAgendamentoServiceTests.TenantId;
        public Guid? UsuarioId => null;
        public Guid? UnidadeId => null;
        public bool EstaAutenticado => true;
    }

    private sealed class ServicoRepositorioFake(Servico? servico) : IServicoRepository
    {
        public Task<IReadOnlyList<Servico>> ListarAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Servico>>(servico is null ? [] : [servico]);

        public Task<Servico?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(servico?.Id == id ? servico : null);

        public Task AdicionarAsync(Servico servico, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<Servico?> ObterAtivoAsync(Guid tenantId, Guid servicoId, CancellationToken cancellationToken = default) =>
            Task.FromResult(servico is { Ativo: true } && servico.TenantId == tenantId && servico.Id == servicoId ? servico : null);
    }

    private sealed class DisponibilidadeFake(ResultadoDisponibilidade resultado) : IDisponibilidadeAgenda
    {
        public DateTimeOffset? FimConsultado { get; private set; }

        public Task<ResultadoDisponibilidade> VerificarAsync(Guid tenantId, Guid unidadeId, Guid profissionalId,
            DateTimeOffset inicio, DateTimeOffset fim, CancellationToken cancellationToken = default)
        {
            FimConsultado = fim;
            return Task.FromResult(resultado);
        }
    }

    private sealed class AgendamentoRepositorioFake : IAgendamentoRepository
    {
        public List<Agendamento> Adicionados { get; } = [];
        public bool Salvo { get; private set; }

        public Task<IReadOnlyList<Agendamento>> ListarAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Agendamento>>(Adicionados);

        public Task<Agendamento?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Adicionados.SingleOrDefault(x => x.Id == id));

        public Task<IReadOnlyList<Agendamento>> ListarPorClienteAsync(Guid clienteId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Agendamento>>(Adicionados.Where(x => x.ClienteId == clienteId).ToList());

        public Task<Agendamento?> ObterPorIdEClienteAsync(Guid id, Guid clienteId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Adicionados.SingleOrDefault(x => x.Id == id && x.ClienteId == clienteId));

        public Task<bool> ExisteConflitoAsync(Guid tenantId, Guid unidadeId, Guid profissionalId,
            DateTimeOffset inicio, DateTimeOffset fim, CancellationToken cancellationToken = default) => Task.FromResult(false);

        public Task AdicionarAsync(Agendamento agendamento, CancellationToken cancellationToken = default)
        {
            Adicionados.Add(agendamento);
            return Task.CompletedTask;
        }

        public Task SalvarAsync(CancellationToken cancellationToken = default)
        {
            Salvo = true;
            return Task.CompletedTask;
        }
    }
}
