using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public interface IProfissionalRepository
{
    Task<IReadOnlyList<Profissional>> ListarAsync(CancellationToken cancellationToken = default);
    Task<Profissional?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AdicionarAsync(Profissional profissional, CancellationToken cancellationToken = default);
    Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default);
}
