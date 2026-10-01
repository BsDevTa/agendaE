using AgendaE.Api.Controllers;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using AgendaE.Dominio.Enums;
using AgendaE.Infraestrutura.Seguranca;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaE.TestesUnitarios;

public sealed class ServicosControllerTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid UsuarioId = Guid.NewGuid();

    [Fact]
    public async Task Listar_RetornaServicosDoTenantComPermissao()
    {
        var servico = new Servico(TenantId, "Corte", 30, 50m);
        var service = new ServicoServiceFake { Servicos = [servico] };
        var fixture = CriarController(service);

        var result = Assert.IsType<OkObjectResult>(await fixture.Controller.Listar(CancellationToken.None));
        var items = Assert.IsAssignableFrom<IEnumerable<ServicoResponse>>(result.Value);

        Assert.Single(items);
        Assert.Equal(Permissoes.ServicosVisualizar, fixture.Autorizacao.UltimaPermissao);
    }

    [Theory]
    [InlineData(PerfilSistema.Proprietario)]
    [InlineData(PerfilSistema.Administrador)]
    [InlineData(PerfilSistema.Recepcao)]
    public async Task PerfisAdministrativosPodemVisualizarCriarEAlterar(PerfilSistema perfil)
    {
        var existente = new Servico(TenantId, "Corte", 30, 50m);
        var fixture = CriarController(new ServicoServiceFake { Servico = existente, Servicos = [existente] }, perfil);

        Assert.IsType<OkObjectResult>(await fixture.Controller.Listar(CancellationToken.None));
        Assert.IsType<CreatedAtActionResult>(await fixture.Controller.Criar(
            new ServicoRequest { Nome = "Coloração", DuracaoMinutos = 90, Preco = 120m },
            CancellationToken.None));
        Assert.IsType<OkObjectResult>(await fixture.Controller.Atualizar(
            existente.Id,
            new ServicoRequest { Nome = "Corte atualizado", DuracaoMinutos = 45, Preco = 65m },
            CancellationToken.None));
        Assert.IsType<OkObjectResult>(await fixture.Controller.AlterarStatus(
            existente.Id,
            new ServicoStatusRequest { Ativo = false },
            CancellationToken.None));
    }

    [Fact]
    public async Task ObterPorId_ExistenteRetorna200()
    {
        var servico = new Servico(TenantId, "Corte", 30, 50m);
        var fixture = CriarController(new ServicoServiceFake { Servico = servico });

        var result = Assert.IsType<OkObjectResult>(await fixture.Controller.ObterPorId(servico.Id, CancellationToken.None));

        Assert.Equal(servico.Id, Assert.IsType<ServicoResponse>(result.Value).Id);
    }

    [Fact]
    public async Task ObterPorId_InexistenteRetorna404()
    {
        var fixture = CriarController(new ServicoServiceFake());

        Assert.IsType<NotFoundResult>(await fixture.Controller.ObterPorId(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task Criar_Retorna201SemTenantNoRequest()
    {
        var service = new ServicoServiceFake();
        var fixture = CriarController(service);
        var request = new ServicoRequest { Nome = " Corte ", Descricao = " Básico ", DuracaoMinutos = 30, Preco = 50m };

        var result = Assert.IsType<CreatedAtActionResult>(await fixture.Controller.Criar(request, CancellationToken.None));

        Assert.Equal(nameof(ServicosController.ObterPorId), result.ActionName);
        Assert.Equal((" Corte ", " Básico ", 30, 50m), service.DadosCriacao);
        Assert.DoesNotContain(typeof(ServicoRequest).GetProperties(), property => property.Name.Contains("Tenant", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(Permissoes.ServicosCriar, fixture.Autorizacao.UltimaPermissao);
    }

    [Fact]
    public async Task Atualizar_ExistenteRetorna200()
    {
        var servico = new Servico(TenantId, "Corte", 30, 50m);
        var fixture = CriarController(new ServicoServiceFake { Servico = servico });

        var result = Assert.IsType<OkObjectResult>(await fixture.Controller.Atualizar(
            servico.Id,
            new ServicoRequest { Nome = "Corte e escova", DuracaoMinutos = 60, Preco = 90m },
            CancellationToken.None));

        var response = Assert.IsType<ServicoResponse>(result.Value);
        Assert.Equal("Corte e escova", response.Nome);
        Assert.Equal(60, response.DuracaoMinutos);
        Assert.Equal(90m, response.Preco);
        Assert.Equal(Permissoes.ServicosAlterar, fixture.Autorizacao.UltimaPermissao);
    }

    [Fact]
    public async Task AlterarStatus_RetornaServicoAtualizado()
    {
        var servico = new Servico(TenantId, "Corte", 30, 50m);
        var fixture = CriarController(new ServicoServiceFake { Servico = servico });

        var result = Assert.IsType<OkObjectResult>(await fixture.Controller.AlterarStatus(
            servico.Id,
            new ServicoStatusRequest { Ativo = false },
            CancellationToken.None));

        Assert.False(Assert.IsType<ServicoResponse>(result.Value).Ativo);
        Assert.Equal(Permissoes.ServicosAlterar, fixture.Autorizacao.UltimaPermissao);
    }

    [Fact]
    public async Task RequestInvalido_Retorna400()
    {
        var fixture = CriarController(new ServicoServiceFake());
        fixture.Controller.ModelState.AddModelError(nameof(ServicoRequest.Nome), "Nome obrigatório.");

        var result = await fixture.Controller.Criar(new ServicoRequest(), CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task ProfissionalSemPermissaoRecebe403NoPut()
    {
        var service = new ServicoServiceFake();
        var fixture = CriarController(service, PerfilSistema.Profissional);

        Assert.IsType<ForbidResult>(await fixture.Controller.Atualizar(Guid.NewGuid(), new ServicoRequest { Nome = "Corte", DuracaoMinutos = 30, Preco = 50m }, CancellationToken.None));
        Assert.Null(service.DadosAtualizacao);
        Assert.Equal(Permissoes.ServicosAlterar, fixture.Autorizacao.UltimaPermissao);
    }

    [Fact]
    public async Task ProfissionalPodeVisualizarMasRecebe403NoPost()
    {
        var fixture = CriarController(new ServicoServiceFake(), PerfilSistema.Profissional);

        Assert.IsType<OkObjectResult>(await fixture.Controller.Listar(CancellationToken.None));
        Assert.IsType<ForbidResult>(await fixture.Controller.Criar(
            new ServicoRequest { Nome = "Corte", DuracaoMinutos = 30, Preco = 50m },
            CancellationToken.None));
    }

    [Fact]
    public async Task ProfissionalSemPermissaoRecebe403NoPatch()
    {
        var service = new ServicoServiceFake();
        var fixture = CriarController(service, PerfilSistema.Profissional);

        Assert.IsType<ForbidResult>(await fixture.Controller.AlterarStatus(Guid.NewGuid(), new ServicoStatusRequest { Ativo = false }, CancellationToken.None));
        Assert.Null(service.StatusSolicitado);
        Assert.Equal(Permissoes.ServicosAlterar, fixture.Autorizacao.UltimaPermissao);
    }

    [Fact]
    public void ControllerExigeJwt()
    {
        Assert.NotNull(typeof(ServicosController).GetCustomAttributes(typeof(AuthorizeAttribute), true).SingleOrDefault());
    }

    [Fact]
    public void PerfilClienteNaoPossuiPermissoesAdministrativasDeServicos()
    {
        Assert.False(PoliticaPermissoes.Tem(PerfilSistema.Cliente, Permissoes.ServicosVisualizar));
        Assert.False(PoliticaPermissoes.Tem(PerfilSistema.Cliente, Permissoes.ServicosCriar));
        Assert.False(PoliticaPermissoes.Tem(PerfilSistema.Cliente, Permissoes.ServicosAlterar));
    }

    [Fact]
    public async Task ClienteRecebe403NoCrudAdministrativoDeServicos()
    {
        var service = new ServicoServiceFake();
        var fixture = CriarController(service, PerfilSistema.Cliente);

        Assert.IsType<ForbidResult>(await fixture.Controller.Listar(CancellationToken.None));
        Assert.IsType<ForbidResult>(await fixture.Controller.Criar(
            new ServicoRequest { Nome = "Corte", DuracaoMinutos = 30, Preco = 50m },
            CancellationToken.None));
        Assert.IsType<ForbidResult>(await fixture.Controller.Atualizar(
            Guid.NewGuid(),
            new ServicoRequest { Nome = "Corte", DuracaoMinutos = 30, Preco = 50m },
            CancellationToken.None));
        Assert.IsType<ForbidResult>(await fixture.Controller.AlterarStatus(
            Guid.NewGuid(),
            new ServicoStatusRequest { Ativo = false },
            CancellationToken.None));
        Assert.Null(service.DadosCriacao);
        Assert.Null(service.DadosAtualizacao);
        Assert.Null(service.StatusSolicitado);
    }

    private static ControllerFixture CriarController(ServicoServiceFake service, PerfilSistema perfil = PerfilSistema.Proprietario)
    {
        var autorizacao = new AutorizacaoFake(perfil);
        return new ControllerFixture(
            new ServicosController(service, autorizacao, new TenantContextFake(UsuarioId, TenantId)),
            autorizacao);
    }

    private sealed record ControllerFixture(ServicosController Controller, AutorizacaoFake Autorizacao);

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

    private sealed class ServicoServiceFake : IServicoService
    {
        public IReadOnlyList<Servico> Servicos { get; init; } = [];
        public Servico? Servico { get; init; }
        public (string Nome, string? Descricao, int DuracaoMinutos, decimal Preco)? DadosCriacao { get; private set; }
        public (Guid Id, string Nome, string? Descricao, int DuracaoMinutos, decimal Preco)? DadosAtualizacao { get; private set; }
        public bool? StatusSolicitado { get; private set; }

        public Task<IReadOnlyList<Servico>> ListarAsync(CancellationToken cancellationToken = default) => Task.FromResult(Servicos);
        public Task<Servico?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(Servico?.Id == id ? Servico : null);
        public Task<Servico> CriarAsync(string nome, string? descricao, int duracaoMinutos, decimal preco, CancellationToken cancellationToken = default)
        {
            DadosCriacao = (nome, descricao, duracaoMinutos, preco);
            return Task.FromResult(new Servico(TenantId, nome, duracaoMinutos, preco, descricao));
        }
        public Task<Servico?> AtualizarAsync(Guid id, string nome, string? descricao, int duracaoMinutos, decimal preco, CancellationToken cancellationToken = default)
        {
            DadosAtualizacao = (id, nome, descricao, duracaoMinutos, preco);
            if (Servico is null || Servico.Id != id)
                return Task.FromResult<Servico?>(null);
            Servico.AtualizarDados(nome, duracaoMinutos, preco, descricao);
            return Task.FromResult<Servico?>(Servico);
        }
        public Task<Servico?> AlterarStatusAsync(Guid id, bool ativo, CancellationToken cancellationToken = default)
        {
            StatusSolicitado = ativo;
            if (Servico is null || Servico.Id != id)
                return Task.FromResult<Servico?>(null);
            Servico.AlterarStatus(ativo);
            return Task.FromResult<Servico?>(Servico);
        }
    }
}
