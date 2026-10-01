using System.Data;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Aplicacao.Servicos;
using AgendaE.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class AgendamentoRepository(AgendaEDbContext dbContext) : IAgendamentoRepository
{
    public async Task<IReadOnlyList<Agendamento>> ListarAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Agendamentos.AsNoTracking()
            .OrderByDescending(x => x.Inicio)
            .ToListAsync(cancellationToken);

    public Task<Agendamento?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Agendamentos.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<bool> ExisteConflitoAsync(Guid tenantId, Guid unidadeId, Guid profissionalId,
        DateTimeOffset inicio, DateTimeOffset fim, CancellationToken cancellationToken = default) =>
        false; // A validação autoritativa ocorre dentro da transação serializável em SalvarAsync.

    public async Task AdicionarAsync(Agendamento agendamento, CancellationToken cancellationToken = default) =>
        await dbContext.Agendamentos.AddAsync(agendamento, cancellationToken);

    public async Task SalvarAsync(CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            // A verificação precisa ocorrer dentro da mesma transação serializável que grava.
            var novos = dbContext.ChangeTracker.Entries<Agendamento>()
                .Where(x => x.State == EntityState.Added).Select(x => x.Entity).ToArray();
            foreach (var novo in novos)
            {
                var conflito = await dbContext.Agendamentos.AsNoTracking().AnyAsync(x => x.Id != novo.Id &&
                    x.TenantId == novo.TenantId && x.UnidadeId == novo.UnidadeId &&
                    x.ProfissionalId == novo.ProfissionalId && x.Status != StatusAgendamento.Cancelado &&
                    x.Inicio < novo.Fim && x.Fim > novo.Inicio, cancellationToken);
                if (conflito) throw new HorarioIndisponivelException();
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
