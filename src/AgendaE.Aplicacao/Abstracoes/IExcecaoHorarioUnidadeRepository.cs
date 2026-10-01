using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public interface IExcecaoHorarioUnidadeRepository
{
    Task<IReadOnlyList<ExcecaoHorarioUnidade>> ListarPorUnidadeAsync(Guid unidadeId, CancellationToken cancellationToken = default);
    Task<ExcecaoHorarioUnidade?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AdicionarAsync(ExcecaoHorarioUnidade excecao, CancellationToken cancellationToken = default);
    Task RemoverAsync(ExcecaoHorarioUnidade excecao, CancellationToken cancellationToken = default);
    Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default);
}
