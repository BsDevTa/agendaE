using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Aplicacao.Servicos;
using AgendaE.Dominio.Entidades;
using AgendaE.Dominio.Enums;
using AgendaE.Infraestrutura.Seguranca;
using AgendaE.Infraestrutura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.TestesUnitarios;

public sealed class AutenticacaoAutorizacaoTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid UsuarioId = Guid.NewGuid();

    [Fact]
    public void Bcrypt_AceitaSenhaCorretaERejeitaIncorreta()
    {
        var bcrypt = new BcryptHashSenha();
        var hash = bcrypt.Gerar("senha-forte");
        Assert.True(bcrypt.Verificar("senha-forte", hash));
        Assert.False(bcrypt.Verificar("senha-errada", hash));
    }

    [Fact]
    public async Task Autenticacao_RejeitaUsuarioInativo()
    {
        var usuario = UsuarioComSenha();
        typeof(Usuario).GetProperty(nameof(Usuario.Ativo))!.SetValue(usuario, false);
        Assert.False((await CriarServico(usuario, new UsuarioTenant(TenantId, UsuarioId, PerfilSistema.Proprietario)).AutenticarAsync(usuario.Email, "senha", TenantId)).Sucesso);
    }

    [Fact]
    public async Task Autenticacao_RejeitaVinculoInativo()
    {
        var usuario = UsuarioComSenha();
        var vinculo = new UsuarioTenant(TenantId, UsuarioId, PerfilSistema.Proprietario);
        typeof(UsuarioTenant).GetProperty(nameof(UsuarioTenant.Ativo))!.SetValue(vinculo, false);
        Assert.False((await CriarServico(usuario, vinculo).AutenticarAsync(usuario.Email, "senha", TenantId)).Sucesso);
    }

    [Fact]
    public async Task Autenticacao_RejeitaUsuarioSemVinculoComTenant()
    {
        var usuario = UsuarioComSenha();
        Assert.False((await CriarServico(usuario, null).AutenticarAsync(usuario.Email, "senha", TenantId)).Sucesso);
    }

    [Fact]
    public async Task Autenticacao_ValidaSenhaEEmiteToken()
    {
        var usuario = UsuarioComSenha();
        Assert.True((await CriarServico(usuario, new UsuarioTenant(TenantId, UsuarioId, PerfilSistema.Proprietario)).AutenticarAsync(usuario.Email, "senha", TenantId)).Sucesso);
    }

    [Fact]
    public async Task PoliticaPermissoes_ConcedeEAnegaPorPerfil()
    {
        Assert.True(PoliticaPermissoes.Tem(PerfilSistema.Recepcao, Permissoes.AgendaCriar));
        Assert.False(PoliticaPermissoes.Tem(PerfilSistema.Cliente, Permissoes.FinanceiroVisualizar));
    }

    private static Usuario UsuarioComSenha()
    {
        var usuario = new Usuario("teste@agendae.local", "Teste");
        typeof(Usuario).GetProperty(nameof(Usuario.SenhaHash))!.SetValue(usuario, new BcryptHashSenha().Gerar("senha"));
        return usuario;
    }

    [Fact]
    public async Task Autenticacao_RejeitaTenantInativo()
    {
        var usuario = UsuarioComSenha();
        var vinculo = new UsuarioTenant(TenantId, UsuarioId, PerfilSistema.Proprietario);
        Assert.False((await CriarServico(usuario, vinculo, tenantAtivo: false).AutenticarAsync(usuario.Email, "senha", TenantId)).Sucesso);
    }

    [Fact]
    public async Task Autenticacao_UsuarioDoTenantANaoAutenticaNoTenantB()
    {
        var usuario = UsuarioComSenha();
        var vinculoTenantA = new UsuarioTenant(TenantId, UsuarioId, PerfilSistema.Proprietario);
        var tenantB = Guid.NewGuid();
        Assert.False((await CriarServico(usuario, vinculoTenantA).AutenticarAsync(usuario.Email, "senha", tenantB)).Sucesso);
    }

    [Fact]
    public async Task Autorizacao_RejeitaTenantInativo()
    {
        var db = CriarDbContext(tenantAtivo: false);
        var autorizacao = new AutorizacaoPermissao(db);
        Assert.False(await autorizacao.TemPermissaoAsync(UsuarioId, TenantId, Permissoes.AgendaCriar));
    }

    [Fact]
    public async Task Autorizacao_UsuarioAtivoVinculoAtivoETenantAtivoRecebePermissaoDoPerfil()
    {
        var db = CriarDbContext(tenantAtivo: true);
        var usuario = await db.Usuarios.SingleAsync();
        var autorizacao = new AutorizacaoPermissao(db);
        Assert.True(await autorizacao.TemPermissaoAsync(usuario.Id, TenantId, Permissoes.AgendaCriar));
    }

    private static AuthenticationService CriarServico(Usuario usuario, UsuarioTenant? vinculo, bool tenantAtivo = true) =>
        new(new RepositorioFake(usuario, vinculo, tenantAtivo), new BcryptHashSenha(), new TokenFake());

    private static AgendaEDbContext CriarDbContext(bool tenantAtivo)
    {
        var options = new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<AgendaEDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new AgendaEDbContext(options, new TenantContextFake(TenantId));
        var usuario = UsuarioComSenha();
        var tenant = new Tenant("Teste", "teste", TipoNegocio.SalaoBeleza);
        typeof(Tenant).GetProperty(nameof(Tenant.Id))!.SetValue(tenant, TenantId);
        typeof(Tenant).GetProperty(nameof(Tenant.Ativo))!.SetValue(tenant, tenantAtivo);
        var vinculo = new UsuarioTenant(TenantId, usuario.Id, PerfilSistema.Recepcao);
        db.Tenants.Add(tenant);
        db.Usuarios.Add(usuario);
        db.UsuariosTenants.Add(vinculo);
        db.SaveChanges();
        return db;
    }

    private sealed class RepositorioFake(
        Usuario usuario,
        UsuarioTenant? vinculo,
        bool tenantAtivo) : IUsuarioAutenticacaoRepositorio
    {
        public Task<(Usuario Usuario, UsuarioTenant Vinculo, bool TenantAtivo)?> ObterPorEmailETenantAsync(string email, Guid tenantId, CancellationToken cancellationToken = default) =>
            Task.FromResult<(Usuario, UsuarioTenant, bool)?>(vinculo is not null && email == usuario.Email && tenantId == vinculo.TenantId ? (usuario, vinculo, tenantAtivo) : null);
    }

    private sealed class TenantContextFake(Guid? tenantId) : AgendaE.Aplicacao.Abstracoes.ITenantContext
    {
        public Guid? TenantId => tenantId;
        public Guid? UsuarioId => null;
        public Guid? UnidadeId => null;
        public bool EstaAutenticado => false;
    }

    private sealed class TokenFake : ITokenAutenticacao
    {
        public TokenAutenticacao Gerar(Usuario usuario, UsuarioTenant vinculo) => new("access", DateTimeOffset.UtcNow.AddMinutes(10), "refresh");
    }
}
