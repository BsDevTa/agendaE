using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public interface IDisponibilidadeProfissionalService
{
    Task<IReadOnlyList<DisponibilidadeProfissional>?> ListarAsync(Guid profissionalId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DisponibilidadeProfissional>?> SubstituirAsync(Guid profissionalId, IReadOnlyList<DisponibilidadeProfissionalRequestData> request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BloqueioAgenda>?> ListarBloqueiosAsync(Guid unidadeId, CancellationToken cancellationToken = default);
    Task<BloqueioAgenda?> CriarBloqueioAsync(Guid unidadeId, DateTimeOffset inicio, DateTimeOffset fim, Guid? profissionalId, string? descricao, CancellationToken cancellationToken = default);
    Task<bool> RemoverBloqueioAsync(Guid unidadeId, Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<IndisponibilidadeProfissional>?> ListarIndisponibilidadesAsync(Guid profissionalId, CancellationToken cancellationToken = default);
    Task<IndisponibilidadeProfissional?> CriarIndisponibilidadeAsync(Guid profissionalId, DateTimeOffset inicio, DateTimeOffset fim, TipoIndisponibilidadeProfissional tipo, string? descricao, CancellationToken cancellationToken = default);
    Task<bool> RemoverIndisponibilidadeAsync(Guid profissionalId, Guid id, CancellationToken cancellationToken = default);
}

public sealed record DisponibilidadeProfissionalRequestData(Guid UnidadeId, DayOfWeek DiaSemana, TimeOnly Inicio, TimeOnly Fim);
