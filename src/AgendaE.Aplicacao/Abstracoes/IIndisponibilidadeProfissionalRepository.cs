using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public interface IIndisponibilidadeProfissionalRepository
{
    Task<IReadOnlyList<IndisponibilidadeProfissional>> ListarPorProfissionalAsync(Guid profissionalId, CancellationToken cancellationToken = default);
    Task<IndisponibilidadeProfissional?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AdicionarAsync(IndisponibilidadeProfissional indisponibilidade, CancellationToken cancellationToken = default);
    Task RemoverAsync(IndisponibilidadeProfissional indisponibilidade, CancellationToken cancellationToken = default);
}
