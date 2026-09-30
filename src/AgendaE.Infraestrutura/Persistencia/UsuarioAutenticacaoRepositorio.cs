using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class UsuarioAutenticacaoRepositorio(AgendaEDbContext db) : IUsuarioAutenticacaoRepositorio
{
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
