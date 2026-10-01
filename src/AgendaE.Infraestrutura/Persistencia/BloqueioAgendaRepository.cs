using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class BloqueioAgendaRepository(AgendaEDbContext dbContext) : IBloqueioAgendaRepository
{
    public async Task<IReadOnlyList<BloqueioAgenda>> ListarPorUnidadeAsync(Guid unidadeId, CancellationToken cancellationToken = default) =>
        await dbContext.BloqueiosAgenda.AsNoTracking()
            .Where(x => x.UnidadeId == unidadeId)
            .OrderBy(x => x.Inicio)
            .ToListAsync(cancellationToken);

    public Task<BloqueioAgenda?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.BloqueiosAgenda.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task AdicionarAsync(BloqueioAgenda bloqueio, CancellationToken cancellationToken = default)
    {
        await dbContext.BloqueiosAgenda.AddAsync(bloqueio, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoverAsync(BloqueioAgenda bloqueio, CancellationToken cancellationToken = default)
    {
        dbContext.BloqueiosAgenda.Remove(bloqueio);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
