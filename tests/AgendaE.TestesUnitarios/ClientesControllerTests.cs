using AgendaE.Api.Controllers;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using AgendaE.Dominio.Enums;
using AgendaE.Infraestrutura.Seguranca;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaE.TestesUnitarios;

public sealed class ClientesControllerTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid UsuarioId = Guid.NewGuid();

    [Fact]
    public async Task Listar_RetornaClientesDoServicoParaUsuarioComPermissao()
    {
        var cliente = new Cliente(TenantId, "Ana");
        var service = new ClienteServiceFake { Clientes = [cliente] };
        var controller = CriarController(service);

        var result = Assert.IsType<OkObjectResult>(await controller.Controller.Listar(CancellationToken.None));
        var items = Assert.IsAssignableFrom<IEnumerable<ClienteResponse>>(result.Value);

        Assert.Single(items);
        Assert.Equal(Permissoes.ClientesVisualizar, controller.Autorizacao.UltimaPermissao);
    }

    [Fact]
    public async Task ObterPorId_ClienteExistenteRetorna200()
    {
        var cliente = new Cliente(TenantId, "Ana");
        var controller = CriarController(new ClienteServiceFake { Cliente = cliente });

        var result = Assert.IsType<OkObjectResult>(await controller.Controller.ObterPorId(cliente.Id, CancellationToken.None));

        Assert.Equal(cliente.Id, Assert.IsType<ClienteResponse>(result.Value).Id);
    }

    [Fact]
    public async Task ObterPorId_ClienteInexistenteRetorna404()
    {
        var controller = CriarController(new ClienteServiceFake());

        Assert.IsType<NotFoundResult>(await controller.Controller.ObterPorId(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task Criar_EncaminhaCamposSemTenantDoRequest()
    {
        var service = new ClienteServiceFake();
        var controller = CriarController(service);
        var request = new ClienteRequest { Nome = " Ana ", Email = "ana@example.test", Telefone = " 123 ", Documento = " X " };

        var result = Assert.IsType<CreatedAtActionResult>(await controller.Controller.Criar(request, CancellationToken.None));

        Assert.Equal(nameof(ClientesController.ObterPorId), result.ActionName);
        Assert.Equal("Ana", Assert.IsType<ClienteResponse>(result.Value).Nome);
        Assert.Equal((" Ana ", "ana@example.test", " 123 ", " X "), service.DadosCriacao);
        Assert.DoesNotContain(typeof(ClienteRequest).GetProperties(), property => property.Name.Contains("Tenant", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(Permissoes.ClientesCriar, controller.Autorizacao.UltimaPermissao);
    }

    [Fact]
    public async Task Atualizar_ClienteExistenteRetorna200()
    {
        var cliente = new Cliente(TenantId, "Ana");
        var service = new ClienteServiceFake { Cliente = cliente };
        var controller = CriarController(service);

        var result = Assert.IsType<OkObjectResult>(await controller.Controller.Atualizar(cliente.Id, new ClienteRequest { Nome = "Ana Maria" }, CancellationToken.None));

        Assert.Equal("Ana Maria", Assert.IsType<ClienteResponse>(result.Value).Nome);
        Assert.Equal(Permissoes.ClientesAlterar, controller.Autorizacao.UltimaPermissao);
    }

    [Fact]
    public async Task AlterarStatus_RetornaClienteAtualizado()
    {
        var cliente = new Cliente(TenantId, "Ana");
        var service = new ClienteServiceFake { Cliente = cliente };
        var controller = CriarController(service);

        var result = Assert.IsType<OkObjectResult>(await controller.Controller.AlterarStatus(cliente.Id, new ClienteStatusRequest { Ativo = false }, CancellationToken.None));

        Assert.False(Assert.IsType<ClienteResponse>(result.Value).Ativo);
        Assert.Equal(Permissoes.ClientesAlterar, controller.Autorizacao.UltimaPermissao);
    }

    [Fact]
    public void ClienteRequest_NomeVazioEInvalido()
    {
        var request = new ClienteRequest { Nome = "" };
        var errors = new List<System.ComponentModel.DataAnnotations.ValidationResult>();

        var valid = System.ComponentModel.DataAnnotations.Validator.TryValidateObject(
            request,
            new System.ComponentModel.DataAnnotations.ValidationContext(request),
            errors,
            validateAllProperties: true);

        Assert.False(valid);
        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(ClienteRequest.Nome)));
    }

    [Fact]
    public async Task RequestInvalido_Retorna400SemCriarCliente()
    {
        var service = new ClienteServiceFake();
        var controller = CriarController(service);
        controller.Controller.ModelState.AddModelError(nameof(ClienteRequest.Nome), "Nome obrigatório.");

        var result = await controller.Controller.Criar(new ClienteRequest(), CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Null(service.DadosCriacao);
    }

    [Fact]
    public async Task ProfissionalSemPermissaoDeAlteracaoRecebe403NoPut()
    {
        var service = new ClienteServiceFake();
        var controller = CriarController(service, PerfilSistema.Profissional);

        Assert.IsType<ForbidResult>(await controller.Controller.Atualizar(Guid.NewGuid(), new ClienteRequest { Nome = "Ana" }, CancellationToken.None));
        Assert.Null(service.DadosAtualizacao);
        Assert.Equal(Permissoes.ClientesAlterar, controller.Autorizacao.UltimaPermissao);
    }

    [Fact]
    public async Task ProfissionalSemPermissaoDeAlteracaoRecebe403NoPatch()
    {
        var service = new ClienteServiceFake();
        var controller = CriarController(service, PerfilSistema.Profissional);

        Assert.IsType<ForbidResult>(await controller.Controller.AlterarStatus(Guid.NewGuid(), new ClienteStatusRequest { Ativo = false }, CancellationToken.None));
        Assert.Null(service.StatusSolicitado);
        Assert.Equal(Permissoes.ClientesAlterar, controller.Autorizacao.UltimaPermissao);
    }

    [Fact]
    public void ControllerExigeJwt()
    {
        Assert.NotNull(typeof(ClientesController).GetCustomAttributes(typeof(AuthorizeAttribute), true).SingleOrDefault());
    }

    private static ControllerFixture CriarController(ClienteServiceFake service, PerfilSistema perfil = PerfilSistema.Proprietario)
    {
        var autorizacao = new AutorizacaoFake(perfil);
        var context = new TenantContextFake(UsuarioId, TenantId);
        return new ControllerFixture(new ClientesController(service, autorizacao, context), autorizacao);
    }

    private sealed record ControllerFixture(ClientesController Controller, AutorizacaoFake Autorizacao)
    {
        public static implicit operator ClientesController(ControllerFixture fixture) => fixture.Controller;
    }

    private sealed class AutorizacaoFake(PerfilSistema perfil) : IAutorizacaoPermissao
    {
        public string? UltimaPermissao { get; private set; }

        public Task<bool> TemPermissaoAsync(Guid usuarioId, Guid tenantId, string permissao, CancellationToken cancellationToken = default)
        {
            UltimaPermissao = permissao;
            return Task.FromResult(usuarioId == UsuarioId && tenantId == TenantId && PoliticaPermissoes.Tem(perfil, permissao));
        }
    }

    private sealed class TenantContextFake(Guid usuarioId, Guid tenantId) : ITenantContext
    {
        public Guid? TenantId => tenantId;
        public Guid? UsuarioId => usuarioId;
        public Guid? UnidadeId => null;
        public bool EstaAutenticado => true;
    }

    private sealed class ClienteServiceFake : IClienteService
    {
        public IReadOnlyList<Cliente> Clientes { get; init; } = [];
        public Cliente? Cliente { get; init; }
        public (string Nome, string? Email, string? Telefone, string? Documento)? DadosCriacao { get; private set; }
        public (Guid Id, string Nome, string? Email, string? Telefone, string? Documento)? DadosAtualizacao { get; private set; }
        public bool? StatusSolicitado { get; private set; }

        public Task<IReadOnlyList<Cliente>> ListarAsync(CancellationToken cancellationToken = default) => Task.FromResult(Clientes);
        public Task<Cliente?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(Cliente?.Id == id ? Cliente : null);

        public Task<Cliente> CriarAsync(string nome, string? email, string? telefone, string? documento, CancellationToken cancellationToken = default)
        {
            DadosCriacao = (nome, email, telefone, documento);
            return Task.FromResult(new Cliente(TenantId, nome, email, telefone, documento));
        }

        public Task<Cliente?> AtualizarAsync(Guid id, string nome, string? email, string? telefone, string? documento, CancellationToken cancellationToken = default)
        {
            DadosAtualizacao = (id, nome, email, telefone, documento);
            if (Cliente is null || Cliente.Id != id)
                return Task.FromResult<Cliente?>(null);
            Cliente.AtualizarDados(nome, email, telefone, documento);
            return Task.FromResult<Cliente?>(Cliente);
        }

        public Task<Cliente?> AlterarStatusAsync(Guid id, bool ativo, CancellationToken cancellationToken = default)
        {
            StatusSolicitado = ativo;
            if (Cliente is null || Cliente.Id != id)
                return Task.FromResult<Cliente?>(null);
            Cliente.AlterarStatus(ativo);
            return Task.FromResult<Cliente?>(Cliente);
        }
    }
}
