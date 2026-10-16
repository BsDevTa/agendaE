using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public interface IAgendaClienteService
{
    Task<IReadOnlyList<Servico>?> ListarServicosAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Unidade>?> ListarUnidadesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Profissional>?> ListarProfissionaisAsync(Guid unidadeId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Agendamento>?> ListarAgendamentosAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HorarioClienteDisponivel>?> ListarHorariosAsync(Guid unidadeId, Guid servicoId, Guid profissionalId, DateOnly data, CancellationToken cancellationToken = default);
    Task<Agendamento?> CriarAsync(Guid unidadeId, Guid servicoId, Guid profissionalId, DateTimeOffset inicio, CancellationToken cancellationToken = default);
    Task<Agendamento?> CancelarAsync(Guid agendamentoId, CancellationToken cancellationToken = default);
    Task<int?> ObterIntervaloAsync(CancellationToken cancellationToken = default);
    Task<int?> AtualizarIntervaloAsync(int minutos, CancellationToken cancellationToken = default);
}

public sealed record HorarioClienteDisponivel(Guid ProfissionalId, DateTimeOffset Inicio, DateTimeOffset Fim);
