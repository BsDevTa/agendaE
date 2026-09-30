using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Infraestrutura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.Infraestrutura.Seguranca;

public sealed class AutorizacaoPermissao(AgendaEDbContext db) : IAutorizacaoPermissao
{
    public async Task<bool> TemPermissaoAsync(Guid usuarioId, Guid tenantId, string permissao, CancellationToken cancellationToken = default)
    {
        if (usuarioId == Guid.Empty || tenantId == Guid.Empty || string.IsNullOrWhiteSpace(permissao)) return false;
        var tenantAtivo = await db.Tenants.AsNoTracking().AnyAsync(x => x.Id == tenantId && x.Ativo, cancellationToken);
        if (!tenantAtivo) return false;
        var usuarioAtivo = await db.Usuarios.AsNoTracking().AnyAsync(x => x.Id == usuarioId && x.Ativo, cancellationToken);
        if (!usuarioAtivo) return false;
        var perfil = await db.UsuariosTenants.IgnoreQueryFilters()
            .Where(v => v.UsuarioId == usuarioId && v.TenantId == tenantId && v.Ativo)
            .Select(v => (AgendaE.Dominio.Enums.PerfilSistema?)v.Perfil)
            .SingleOrDefaultAsync(cancellationToken);
        return perfil.HasValue && PoliticaPermissoes.Tem(perfil.Value, permissao);
    }
}
