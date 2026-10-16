using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class ProfissionalUnidadeRepository(AgendaEDbContext dbContext) : IProfissionalUnidadeRepository
{
    public async Task<IReadOnlyList<ProfissionalUnidade>> ListarPorProfissionalAsync(Guid profissionalId, CancellationToken cancellationToken = default) =>
        await dbContext.ProfissionaisUnidades.AsNoTracking()
            .Where(x => x.ProfissionalId == profissionalId)
            .OrderBy(x => x.UnidadeId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ProfissionalUnidade>> ListarAtivosPorUnidadeAsync(Guid unidadeId, CancellationToken cancellationToken = default) =>
        await dbContext.ProfissionaisUnidades.AsNoTracking()
            .Where(x => x.UnidadeId == unidadeId && x.Ativo)
            .OrderBy(x => x.ProfissionalId)
            .ToListAsync(cancellationToken);

    public Task<ProfissionalUnidade?> ObterPorChaveAsync(Guid profissionalId, Guid unidadeId, CancellationToken cancellationToken = default) =>
        dbContext.ProfissionaisUnidades.AsNoTracking()
            .SingleOrDefaultAsync(x => x.ProfissionalId == profissionalId && x.UnidadeId == unidadeId, cancellationToken);

    public async Task AdicionarAsync(ProfissionalUnidade vinculo, CancellationToken cancellationToken = default)
    {
        await dbContext.ProfissionaisUnidades.AddAsync(vinculo, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoverAsync(ProfissionalUnidade vinculo, CancellationToken cancellationToken = default)
    {
        dbContext.ProfissionaisUnidades.Remove(vinculo);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
