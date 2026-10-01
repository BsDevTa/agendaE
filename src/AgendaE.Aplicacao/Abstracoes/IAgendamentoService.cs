using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public interface IAgendamentoService
{
    Task<IReadOnlyList<Agendamento>> ListarAsync(CancellationToken cancellationToken = default);
    Task<Agendamento?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Agendamento?> CriarAsync(Guid unidadeId, Guid profissionalId, Guid clienteId, Guid servicoId, DateTimeOffset inicio, CancellationToken cancellationToken = default);
    Task<Agendamento?> CancelarAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Agendamento?> ConcluirAsync(Guid id, CancellationToken cancellationToken = default);
}
