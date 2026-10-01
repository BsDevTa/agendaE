using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class UnidadeRepository(AgendaEDbContext dbContext) : IUnidadeRepository
{
    public async Task<IReadOnlyList<Unidade>> ListarAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Unidades.AsNoTracking().ToListAsync(cancellationToken);

    public Task<Unidade?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Unidades.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task AdicionarAsync(Unidade unidade, CancellationToken cancellationToken = default)
    {
        await dbContext.Unidades.AddAsync(unidade, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
