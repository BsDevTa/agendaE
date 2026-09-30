using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class ServicoRepository(AgendaEDbContext dbContext) : IServicoRepository
{
    public Task<Servico?> ObterAtivoAsync(Guid tenantId, Guid servicoId, CancellationToken cancellationToken = default) =>
        dbContext.Servicos.AsNoTracking()
            .SingleOrDefaultAsync(x => x.TenantId == tenantId && x.Id == servicoId && x.Ativo, cancellationToken);
}
