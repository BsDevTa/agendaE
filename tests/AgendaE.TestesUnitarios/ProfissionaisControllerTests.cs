using AgendaE.Api.Controllers;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using AgendaE.Dominio.Enums;
using AgendaE.Infraestrutura.Seguranca;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaE.TestesUnitarios;

public sealed class ProfissionaisControllerTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid UsuarioId = Guid.NewGuid();
    private static readonly Guid UnidadeId = Guid.NewGuid();

    [Fact]
    public async Task Listar_RetornaProfissionaisDoTenant()
    {
        var profissional = new Profissional(TenantId, "Ana Profissional", UsuarioId);
        var service = new ProfissionalServiceFake { Profissionais = [profissional] };
        var controller = CriarController(service);

        var result = Assert.IsType<OkObjectResult>(await controller.Controller.Listar(CancellationToken.None));
        var items = Assert.IsAssignableFrom<IEnumerable<ProfissionalResponse>>(result.Value);

        Assert.Single(items);
        Assert.Equal(Permissoes.ProfissionaisVisualizar, controller.Autorizacao.UltimaPermissao);
    }

    [Fact]
    public async Task Criar_EncaminhaCamposSemTenantDoRequest()
    {
        var service = new ProfissionalServiceFake();
        var controller = CriarController(service);
        var request = new ProfissionalRequest { Nome = " Ana ", UsuarioId = UsuarioId };

        var result = Assert.IsType<CreatedAtActionResult>(await controller.Controller.Criar(request, CancellationToken.None));

        Assert.Equal(nameof(ProfissionaisController.ObterPorId), result.ActionName);
        Assert.Equal("Ana", Assert.IsType<ProfissionalResponse>(result.Value).Nome);
        Assert.Equal((" Ana ", UsuarioId), service.DadosCriacao);
        Assert.Equal(Permissoes.ProfissionaisCriar, controller.Autorizacao.UltimaPermissao);
    }

    [Fact]
    public async Task Atualizar_ProfissionalExistenteRetorna200()
    {
        var profissional = new Profissional(TenantId, "Ana", UsuarioId);
        var service = new ProfissionalServiceFake { Profissional = profissional };
        var controller = CriarController(service);

        var result = Assert.IsType<OkObjectResult>(await controller.Controller.Atualizar(profissional.Id, new ProfissionalRequest { Nome = "Ana Maria", UsuarioId = UsuarioId }, CancellationToken.None));

        Assert.Equal("Ana Maria", Assert.IsType<ProfissionalResponse>(result.Value).Nome);
        Assert.Equal(Permissoes.ProfissionaisAlterar, controller.Autorizacao.UltimaPermissao);
    }

    [Fact]
    public async Task AlterarStatus_RetornaProfissionalAtualizado()
    {
        var profissional = new Profissional(TenantId, "Ana", UsuarioId);
        var service = new ProfissionalServiceFake { Profissional = profissional };
        var controller = CriarController(service);

        var result = Assert.IsType<OkObjectResult>(await controller.Controller.AlterarStatus(profissional.Id, new ProfissionalStatusRequest { Ativo = false }, CancellationToken.None));

        Assert.False(Assert.IsType<ProfissionalResponse>(result.Value).Ativo);
        Assert.Equal(Permissoes.ProfissionaisAlterar, controller.Autorizacao.UltimaPermissao);
    }

    [Fact]
    public async Task VincularUnidade_CriaVinculoSemCrossTenant()
    {
        var profissional = new Profissional(TenantId, "Ana", UsuarioId);
        var unidade = new Unidade(TenantId, Guid.NewGuid(), "Unidade A", "UTC");
        var service = new ProfissionalServiceFake { Profissional = profissional, Unidade = unidade, Vinculo = new ProfissionalUnidade(TenantId, profissional.Id, unidade.Id) };
        var controller = CriarController(service);

        var result = Assert.IsType<CreatedAtActionResult>(await controller.Controller.VincularUnidade(profissional.Id, unidade.Id, CancellationToken.None));

        var response = Assert.IsType<ProfissionalUnidadeResponse>(result.Value);
        Assert.Equal(profissional.Id, response.ProfissionalId);
        Assert.Equal(unidade.Id, response.UnidadeId);
        Assert.Equal(Permissoes.ProfissionaisAlterar, controller.Autorizacao.UltimaPermissao);
    }

    [Fact]
    public async Task ProfissionalSemPermissaoRecebe403NoPut()
    {
        var service = new ProfissionalServiceFake();
        var controller = CriarController(service, PerfilSistema.Profissional);

        Assert.IsType<ForbidResult>(await controller.Controller.Atualizar(Guid.NewGuid(), new ProfissionalRequest { Nome = "Ana" }, CancellationToken.None));
        Assert.Equal(Permissoes.ProfissionaisAlterar, controller.Autorizacao.UltimaPermissao);
    }

    [Fact]
    public void ControllerExigeJwt()
    {
        Assert.NotNull(typeof(ProfissionaisController).GetCustomAttributes(typeof(AuthorizeAttribute), true).SingleOrDefault());
    }

    private static ControllerFixture CriarController(ProfissionalServiceFake service, PerfilSistema perfil = PerfilSistema.Proprietario)
    {
        var autorizacao = new AutorizacaoFake(perfil);
        var context = new TenantContextFake(UsuarioId, TenantId);
        return new ControllerFixture(new ProfissionaisController(service, autorizacao, context), autorizacao);
    }

    private sealed record ControllerFixture(ProfissionaisController Controller, AutorizacaoFake Autorizacao)
    {
        public static implicit operator ProfissionaisController(ControllerFixture fixture) => fixture.Controller;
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

    private sealed class ProfissionalServiceFake : IProfissionalService
    {
        public IReadOnlyList<Profissional> Profissionais { get; init; } = [];
        public Profissional? Profissional { get; init; }
        public Unidade? Unidade { get; init; }
        public ProfissionalUnidade? Vinculo { get; init; }
        public (string Nome, Guid? UsuarioId)? DadosCriacao { get; private set; }
        public (Guid Id, string Nome, Guid? UsuarioId)? DadosAtualizacao { get; private set; }
        public bool? StatusSolicitado { get; private set; }

        public Task<IReadOnlyList<Profissional>> ListarAsync(CancellationToken cancellationToken = default) => Task.FromResult(Profissionais);
        public Task<Profissional?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(Profissional?.Id == id ? Profissional : null);

        public Task<Profissional> CriarAsync(string nome, Guid? usuarioId, CancellationToken cancellationToken = default)
        {
            DadosCriacao = (nome, usuarioId);
            return Task.FromResult(new Profissional(TenantId, nome, usuarioId));
        }

        public Task<Profissional?> AtualizarAsync(Guid id, string nome, Guid? usuarioId, CancellationToken cancellationToken = default)
        {
            DadosAtualizacao = (id, nome, usuarioId);
            if (Profissional is null || Profissional.Id != id)
                return Task.FromResult<Profissional?>(null);
            Profissional.AtualizarDados(nome, usuarioId);
            return Task.FromResult<Profissional?>(Profissional);
        }

        public Task<Profissional?> AlterarStatusAsync(Guid id, bool ativo, CancellationToken cancellationToken = default)
        {
            StatusSolicitado = ativo;
            if (Profissional is null || Profissional.Id != id)
                return Task.FromResult<Profissional?>(null);
            Profissional.AlterarStatus(ativo);
            return Task.FromResult<Profissional?>(Profissional);
        }

        public Task<IReadOnlyList<ProfissionalUnidade>> ListarUnidadesAsync(Guid profissionalId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<ProfissionalUnidade>>(Vinculo is not null ? [Vinculo] : []);

        public Task<ProfissionalUnidade?> VincularUnidadeAsync(Guid profissionalId, Guid unidadeId, CancellationToken cancellationToken = default)
            => Task.FromResult(Profissional?.Id == profissionalId && Unidade?.Id == unidadeId ? Vinculo : null);

        public Task<bool> RemoverVinculoAsync(Guid profissionalId, Guid unidadeId, CancellationToken cancellationToken = default)
            => Task.FromResult(true);
    }
}
