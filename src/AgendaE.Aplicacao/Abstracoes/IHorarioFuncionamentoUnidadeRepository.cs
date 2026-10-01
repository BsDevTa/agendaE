using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public interface IHorarioFuncionamentoUnidadeRepository
{
    Task<IReadOnlyList<HorarioFuncionamentoUnidade>> ListarPorUnidadeAsync(Guid unidadeId, CancellationToken cancellationToken = default);
    Task AdicionarAsync(HorarioFuncionamentoUnidade horario, CancellationToken cancellationToken = default);
    Task RemoverAsync(HorarioFuncionamentoUnidade horario, CancellationToken cancellationToken = default);
    Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default);
}
