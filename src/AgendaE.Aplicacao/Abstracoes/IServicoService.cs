using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public interface IServicoService
{
    Task<IReadOnlyList<Servico>> ListarAsync(CancellationToken cancellationToken = default);
    Task<Servico?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Servico> CriarAsync(string nome, string? descricao, int duracaoMinutos, decimal preco, CancellationToken cancellationToken = default);
    Task<Servico?> AtualizarAsync(Guid id, string nome, string? descricao, int duracaoMinutos, decimal preco, CancellationToken cancellationToken = default);
    Task<Servico?> AlterarStatusAsync(Guid id, bool ativo, CancellationToken cancellationToken = default);
}
