using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public interface IServicoRepository
{
    Task<IReadOnlyList<Servico>> ListarAsync(CancellationToken cancellationToken = default);
    Task<Servico?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AdicionarAsync(Servico servico, CancellationToken cancellationToken = default);
    Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default);
    Task<Servico?> ObterAtivoAsync(Guid tenantId, Guid servicoId, CancellationToken cancellationToken = default);
}
