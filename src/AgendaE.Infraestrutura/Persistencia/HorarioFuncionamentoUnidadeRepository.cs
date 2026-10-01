using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class HorarioFuncionamentoUnidadeRepository(AgendaEDbContext dbContext) : IHorarioFuncionamentoUnidadeRepository
{
    public async Task<IReadOnlyList<HorarioFuncionamentoUnidade>> ListarPorUnidadeAsync(Guid unidadeId, CancellationToken cancellationToken = default) =>
        await dbContext.HorariosFuncionamentoUnidade.AsNoTracking()
            .Where(x => x.UnidadeId == unidadeId)
            .OrderBy(x => x.DiaSemana)
            .ThenBy(x => x.Inicio)
            .ToListAsync(cancellationToken);

    public async Task AdicionarAsync(HorarioFuncionamentoUnidade horario, CancellationToken cancellationToken = default)
    {
        await dbContext.HorariosFuncionamentoUnidade.AddAsync(horario, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoverAsync(HorarioFuncionamentoUnidade horario, CancellationToken cancellationToken = default)
    {
        dbContext.HorariosFuncionamentoUnidade.Remove(horario);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
