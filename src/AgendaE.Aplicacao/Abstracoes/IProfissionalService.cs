using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public interface IProfissionalService
{
    Task<IReadOnlyList<Profissional>> ListarAsync(CancellationToken cancellationToken = default);
    Task<Profissional?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Profissional> CriarAsync(string nome, Guid? usuarioId, CancellationToken cancellationToken = default);
    Task<Profissional?> AtualizarAsync(Guid id, string nome, Guid? usuarioId, CancellationToken cancellationToken = default);
    Task<Profissional?> AlterarStatusAsync(Guid id, bool ativo, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProfissionalUnidade>> ListarUnidadesAsync(Guid profissionalId, CancellationToken cancellationToken = default);
    Task<ProfissionalUnidade?> VincularUnidadeAsync(Guid profissionalId, Guid unidadeId, CancellationToken cancellationToken = default);
    Task<bool> RemoverVinculoAsync(Guid profissionalId, Guid unidadeId, CancellationToken cancellationToken = default);
}
