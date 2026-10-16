using System.Data;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Aplicacao.Servicos;
using AgendaE.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class AgendamentoRepository(AgendaEDbContext dbContext) : IAgendamentoRepository
{
    public async Task<IReadOnlyList<Agendamento>> ListarAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Agendamentos.AsNoTracking()
            .Include(x => x.Cliente)
            .Include(x => x.Profissional)
            .Include(x => x.Servico)
            .Include(x => x.Unidade)
            .OrderByDescending(x => x.Inicio)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Agendamento>> ListarPorClienteAsync(Guid clienteId, CancellationToken cancellationToken = default) =>
        await dbContext.Agendamentos.AsNoTracking()
            .Include(x => x.Servico)
            .Include(x => x.Unidade)
            .Include(x => x.Profissional)
            .Where(x => x.ClienteId == clienteId)
            .OrderByDescending(x => x.Inicio)
            .ToListAsync(cancellationToken);

    public Task<Agendamento?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Agendamentos.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<Agendamento?> ObterPorIdEClienteAsync(Guid id, Guid clienteId, CancellationToken cancellationToken = default) =>
        dbContext.Agendamentos.SingleOrDefaultAsync(x => x.Id == id && x.ClienteId == clienteId, cancellationToken);

    public async Task<bool> ExisteConflitoAsync(Guid tenantId, Guid unidadeId, Guid profissionalId,
        DateTimeOffset inicio, DateTimeOffset fim, CancellationToken cancellationToken = default) =>
        false; // A validação autoritativa ocorre dentro da transação serializável em SalvarAsync.

    public async Task AdicionarAsync(Agendamento agendamento, CancellationToken cancellationToken = default) =>
        await dbContext.Agendamentos.AddAsync(agendamento, cancellationToken);

    public async Task SalvarAsync(CancellationToken cancellationToken = default)
    {
        const int maximoTentativas = 3;
        for (var tentativa = 0; tentativa < maximoTentativas; tentativa++)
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
                return;
            }
            catch (Exception ex) when (EhDeadlockMySql(ex) && tentativa < maximoTentativas - 1)
            {
                await transaction.RollbackAsync(cancellationToken);
                await Task.Delay(TimeSpan.FromMilliseconds(25 * (tentativa + 1)), cancellationToken);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }
    }

    private static bool EhDeadlockMySql(Exception exception)
    {
        for (var atual = exception; atual is not null; atual = atual.InnerException!)
            if (atual is MySqlException { Number: 1213 })
                return true;

        return false;
    }
}
