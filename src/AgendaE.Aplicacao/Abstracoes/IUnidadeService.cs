using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public interface IUnidadeService
{
    Task<IReadOnlyList<Unidade>> ListarAsync(CancellationToken cancellationToken = default);
    Task<Unidade?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Unidade> CriarAsync(Guid estabelecimentoId, string nome, string? fusoHorario, CancellationToken cancellationToken = default);
    Task<Unidade?> AtualizarAsync(Guid id, Guid estabelecimentoId, string nome, string? fusoHorario, CancellationToken cancellationToken = default);
    Task<Unidade?> AlterarStatusAsync(Guid id, bool ativo, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HorarioFuncionamentoUnidade>> ListarHorariosAsync(Guid unidadeId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HorarioFuncionamentoUnidade>> AtualizarHorariosAsync(Guid unidadeId, IReadOnlyList<HorarioFuncionamentoUnidadeRequestData> horarios, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ExcecaoHorarioUnidade>> ListarExcecoesAsync(Guid unidadeId, CancellationToken cancellationToken = default);
    Task<ExcecaoHorarioUnidade> CriarExcecaoAsync(Guid unidadeId, DateOnly data, TimeOnly? inicio, TimeOnly? fim, bool fechada, string? descricao, CancellationToken cancellationToken = default);
    Task<ExcecaoHorarioUnidade?> AtualizarExcecaoAsync(Guid unidadeId, Guid excecaoId, DateOnly data, TimeOnly? inicio, TimeOnly? fim, bool fechada, string? descricao, CancellationToken cancellationToken = default);
    Task<bool> RemoverExcecaoAsync(Guid unidadeId, Guid excecaoId, CancellationToken cancellationToken = default);
}

public sealed record HorarioFuncionamentoUnidadeRequestData(DayOfWeek DiaSemana, TimeOnly Inicio, TimeOnly Fim);
