namespace AgendaE.Aplicacao.Abstracoes;

public interface IConviteClienteRepositorio
{
    Task<bool> CriarAsync(Guid clienteId, Guid tenantId, Guid criadoPorUsuarioId, string tokenHash, DateTimeOffset expiraEm, CancellationToken cancellationToken = default);
    Task<bool> AceitarAsync(string tokenHash, Guid? usuarioAutenticadoId, string? senhaHashNovoUsuario, CancellationToken cancellationToken = default);
}
