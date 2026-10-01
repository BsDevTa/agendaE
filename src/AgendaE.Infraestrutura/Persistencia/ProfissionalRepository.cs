using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class ProfissionalRepository(AgendaEDbContext dbContext) : IProfissionalRepository
{
    public async Task<IReadOnlyList<Profissional>> ListarAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Profissionais.AsNoTracking().ToListAsync(cancellationToken);

    public Task<Profissional?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Profissionais.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task AdicionarAsync(Profissional profissional, CancellationToken cancellationToken = default)
    {
        await dbContext.Profissionais.AddAsync(profissional, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
