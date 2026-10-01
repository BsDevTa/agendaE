using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class IndisponibilidadeProfissionalRepository(AgendaEDbContext dbContext) : IIndisponibilidadeProfissionalRepository
{
    public async Task<IReadOnlyList<IndisponibilidadeProfissional>> ListarPorProfissionalAsync(Guid profissionalId, CancellationToken cancellationToken = default) =>
        await dbContext.IndisponibilidadesProfissionais.AsNoTracking()
            .Where(x => x.ProfissionalId == profissionalId)
            .OrderBy(x => x.Inicio)
            .ToListAsync(cancellationToken);

    public Task<IndisponibilidadeProfissional?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.IndisponibilidadesProfissionais.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task AdicionarAsync(IndisponibilidadeProfissional indisponibilidade, CancellationToken cancellationToken = default)
    {
        await dbContext.IndisponibilidadesProfissionais.AddAsync(indisponibilidade, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoverAsync(IndisponibilidadeProfissional indisponibilidade, CancellationToken cancellationToken = default)
    {
        dbContext.IndisponibilidadesProfissionais.Remove(indisponibilidade);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
