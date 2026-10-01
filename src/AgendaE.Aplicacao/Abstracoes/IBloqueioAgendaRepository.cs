using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public interface IBloqueioAgendaRepository
{
    Task<IReadOnlyList<BloqueioAgenda>> ListarPorUnidadeAsync(Guid unidadeId, CancellationToken cancellationToken = default);
    Task<BloqueioAgenda?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AdicionarAsync(BloqueioAgenda bloqueio, CancellationToken cancellationToken = default);
    Task RemoverAsync(BloqueioAgenda bloqueio, CancellationToken cancellationToken = default);
}
