using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class DisponibilidadeProfissionalRepository(AgendaEDbContext dbContext) : IDisponibilidadeProfissionalRepository
{
    public async Task<IReadOnlyList<DisponibilidadeProfissional>> ListarPorProfissionalAsync(Guid profissionalId, CancellationToken cancellationToken = default) =>
        await dbContext.DisponibilidadesProfissionais.AsNoTracking()
            .Where(x => x.ProfissionalId == profissionalId)
            .OrderBy(x => x.UnidadeId).ThenBy(x => x.DiaSemana).ThenBy(x => x.Inicio)
            .ToListAsync(cancellationToken);

    public async Task SubstituirPorProfissionalAsync(Guid profissionalId, IReadOnlyList<DisponibilidadeProfissional> disponibilidades, CancellationToken cancellationToken = default)
    {
        var consulta = dbContext.DisponibilidadesProfissionais.Where(x => x.ProfissionalId == profissionalId);
        if (dbContext.Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory")
        {
            var atuais = await consulta.ToListAsync(cancellationToken);
            dbContext.DisponibilidadesProfissionais.RemoveRange(atuais);
        }
        else
        {
            await consulta.ExecuteDeleteAsync(cancellationToken);
        }

        await dbContext.DisponibilidadesProfissionais.AddRangeAsync(disponibilidades, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
