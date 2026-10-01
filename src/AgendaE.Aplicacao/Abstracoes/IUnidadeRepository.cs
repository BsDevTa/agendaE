using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public interface IUnidadeRepository
{
    Task<IReadOnlyList<Unidade>> ListarAsync(CancellationToken cancellationToken = default);
    Task<Unidade?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AdicionarAsync(Unidade unidade, CancellationToken cancellationToken = default);
    Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default);
}
