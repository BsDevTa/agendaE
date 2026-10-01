using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public interface IClienteService
{
    Task<IReadOnlyList<Cliente>> ListarAsync(CancellationToken cancellationToken = default);
    Task<Cliente?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Cliente> CriarAsync(string nome, string? email, string? telefone, string? documento, CancellationToken cancellationToken = default);
    Task<Cliente?> AtualizarAsync(Guid id, string nome, string? email, string? telefone, string? documento, CancellationToken cancellationToken = default);
    Task<Cliente?> AlterarStatusAsync(Guid id, bool ativo, CancellationToken cancellationToken = default);
}
