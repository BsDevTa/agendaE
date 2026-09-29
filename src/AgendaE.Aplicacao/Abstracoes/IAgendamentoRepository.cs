using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public interface IAgendamentoRepository
{
    Task<bool> ExisteConflitoAsync(Guid tenantId, Guid unidadeId, Guid profissionalId,
        DateTimeOffset inicio, DateTimeOffset fim, CancellationToken cancellationToken = default);
    Task AdicionarAsync(Agendamento agendamento, CancellationToken cancellationToken = default);
    Task SalvarAsync(CancellationToken cancellationToken = default);
}
