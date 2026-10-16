using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public interface IProfissionalUnidadeRepository
{
    Task<IReadOnlyList<ProfissionalUnidade>> ListarPorProfissionalAsync(Guid profissionalId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProfissionalUnidade>> ListarAtivosPorUnidadeAsync(Guid unidadeId, CancellationToken cancellationToken = default);
    Task<ProfissionalUnidade?> ObterPorChaveAsync(Guid profissionalId, Guid unidadeId, CancellationToken cancellationToken = default);
    Task AdicionarAsync(ProfissionalUnidade vinculo, CancellationToken cancellationToken = default);
    Task RemoverAsync(ProfissionalUnidade vinculo, CancellationToken cancellationToken = default);
    Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default);
}
