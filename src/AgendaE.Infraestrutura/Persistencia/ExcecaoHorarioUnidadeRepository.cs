using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class ExcecaoHorarioUnidadeRepository(AgendaEDbContext dbContext) : IExcecaoHorarioUnidadeRepository
{
    public async Task<IReadOnlyList<ExcecaoHorarioUnidade>> ListarPorUnidadeAsync(Guid unidadeId, CancellationToken cancellationToken = default) =>
        await dbContext.ExcecoesHorarioUnidade.AsNoTracking()
            .Where(x => x.UnidadeId == unidadeId)
            .OrderBy(x => x.Data)
            .ThenBy(x => x.Inicio ?? TimeOnly.MinValue)
            .ToListAsync(cancellationToken);

    public Task<ExcecaoHorarioUnidade?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.ExcecoesHorarioUnidade.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task AdicionarAsync(ExcecaoHorarioUnidade excecao, CancellationToken cancellationToken = default)
    {
        await dbContext.ExcecoesHorarioUnidade.AddAsync(excecao, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoverAsync(ExcecaoHorarioUnidade excecao, CancellationToken cancellationToken = default)
    {
        dbContext.ExcecoesHorarioUnidade.Remove(excecao);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
