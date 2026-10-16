using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public interface IAgendamentoRepository
{
    Task<IReadOnlyList<Agendamento>> ListarAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Agendamento>> ListarPorClienteAsync(Guid clienteId, CancellationToken cancellationToken = default);
    Task<Agendamento?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Agendamento?> ObterPorIdEClienteAsync(Guid id, Guid clienteId, CancellationToken cancellationToken = default);
    Task<bool> ExisteConflitoAsync(Guid tenantId, Guid unidadeId, Guid profissionalId,
        DateTimeOffset inicio, DateTimeOffset fim, CancellationToken cancellationToken = default);
    Task AdicionarAsync(Agendamento agendamento, CancellationToken cancellationToken = default);
    Task SalvarAsync(CancellationToken cancellationToken = default);
}
