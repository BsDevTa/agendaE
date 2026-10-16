using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class TenantConfiguracaoRepository(AgendaEDbContext db) : ITenantConfiguracaoRepository
{
    public Task<Tenant?> ObterAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
        db.Tenants.SingleOrDefaultAsync(x => x.Id == tenantId, cancellationToken);

    public Task SalvarAsync(CancellationToken cancellationToken = default) => db.SaveChangesAsync(cancellationToken);
}
