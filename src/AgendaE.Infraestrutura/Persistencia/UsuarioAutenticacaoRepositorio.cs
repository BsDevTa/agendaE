using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class UsuarioAutenticacaoRepositorio(AgendaEDbContext db) : IUsuarioAutenticacaoRepositorio
{
    public Task<DadosIdentidadeAutenticada?> ObterIdentidadeAsync(Guid usuarioId, Guid tenantId, CancellationToken cancellationToken = default) =>
        (from usuario in db.Usuarios.AsNoTracking()
         join vinculo in db.UsuariosTenants.IgnoreQueryFilters().AsNoTracking()
             on usuario.Id equals vinculo.UsuarioId
         join tenant in db.Tenants.AsNoTracking()
             on vinculo.TenantId equals tenant.Id
         where usuario.Id == usuarioId && usuario.Ativo &&
             vinculo.TenantId == tenantId && vinculo.Ativo && tenant.Ativo
         select new DadosIdentidadeAutenticada(usuario.Nome, tenant.Nome, tenant.TipoNegocio))
        .SingleOrDefaultAsync(cancellationToken);

    public async Task<(Usuario Usuario, UsuarioTenant Vinculo, bool TenantAtivo)?> ObterPorEmailETenantAsync(string email, Guid tenantId, CancellationToken cancellationToken = default)
    {
        var usuario = await db.Usuarios.AsNoTracking().SingleOrDefaultAsync(x => x.Email == email, cancellationToken);
        if (usuario is null) return null;
        var vinculo = await db.UsuariosTenants.IgnoreQueryFilters().AsNoTracking()
            .SingleOrDefaultAsync(x => x.UsuarioId == usuario.Id && x.TenantId == tenantId, cancellationToken);
        if (vinculo is null) return null;
        var tenantAtivo = await db.Tenants.AsNoTracking()
            .AnyAsync(x => x.Id == vinculo.TenantId && x.Ativo, cancellationToken);
        return (usuario, vinculo, tenantAtivo);
    }
}
