using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public interface IDisponibilidadeProfissionalRepository
{
    Task<IReadOnlyList<DisponibilidadeProfissional>> ListarPorProfissionalAsync(Guid profissionalId, CancellationToken cancellationToken = default);
    Task SubstituirPorProfissionalAsync(Guid profissionalId, IReadOnlyList<DisponibilidadeProfissional> disponibilidades, CancellationToken cancellationToken = default);
}
