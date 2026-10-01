using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using AgendaE.Dominio.Enums;
using AgendaE.Infraestrutura.Persistencia;
using AgendaE.Infraestrutura.Seguranca;
using Microsoft.EntityFrameworkCore;

public static class DevelopmentDataSeeder
{
    private const string TenantSlug = "agendae-demo";
    private const string AdminEmail = "admin@agendae.local";
    private const string AdminPassword = "AgendaE@123";

    public static async Task<Guid> SeedAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        var tenantContext = new DevelopmentTenantContext();
        var options = new DbContextOptionsBuilder<AgendaEDbContext>()
            .UseMySQL(connectionString)
            .Options;

        await using var db = new AgendaEDbContext(options, tenantContext);
        await db.Database.MigrateAsync(cancellationToken);

        var tenant = await db.Tenants.SingleOrDefaultAsync(x => x.Slug == TenantSlug, cancellationToken);
        if (tenant is null)
        {
            tenant = new Tenant("AgendaE Demo", TenantSlug, TipoNegocio.SalaoBeleza);
            db.Tenants.Add(tenant);
        }

        tenantContext.TenantId = tenant.Id;

        var hashSenha = new BcryptHashSenha().Gerar(AdminPassword);
        var usuario = await db.Usuarios.SingleOrDefaultAsync(x => x.Email == AdminEmail, cancellationToken);
        if (usuario is null)
        {
            usuario = new Usuario(AdminEmail, "Administrador AgendaE Demo");
            db.Usuarios.Add(usuario);
        }

        DefinirSenha(usuario, hashSenha);
        DefinirAtivo(usuario, true);

        var vinculo = await db.UsuariosTenants
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(x => x.TenantId == tenant.Id && x.UsuarioId == usuario.Id, cancellationToken);
        if (vinculo is null)
        {
            vinculo = new UsuarioTenant(tenant.Id, usuario.Id, PerfilSistema.Proprietario);
            db.UsuariosTenants.Add(vinculo);
        }
        else
        {
            DefinirPerfil(vinculo, PerfilSistema.Proprietario);
            DefinirAtivo(vinculo, true);
        }

        await db.SaveChangesAsync(cancellationToken);
        return tenant.Id;
    }

    private static void DefinirSenha(Usuario usuario, string hash)
    {
        typeof(Usuario).GetProperty(nameof(Usuario.SenhaHash))!.SetValue(usuario, hash);
    }

    private static void DefinirAtivo(object entidade, bool ativo)
    {
        entidade.GetType().GetProperty(nameof(Usuario.Ativo))!.SetValue(entidade, ativo);
    }

    private static void DefinirPerfil(UsuarioTenant vinculo, PerfilSistema perfil)
    {
        typeof(UsuarioTenant).GetProperty(nameof(UsuarioTenant.Perfil))!.SetValue(vinculo, perfil);
    }

    private sealed class DevelopmentTenantContext : ITenantContext
    {
        public Guid? TenantId { get; set; }
        public Guid? UsuarioId => null;
        public Guid? UnidadeId => null;
        public bool EstaAutenticado => false;
    }
}
