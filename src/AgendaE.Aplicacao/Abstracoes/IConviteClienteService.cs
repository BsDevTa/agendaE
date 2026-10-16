namespace AgendaE.Aplicacao.Abstracoes;

public interface IConviteClienteService
{
    Task<ConviteClienteCriado?> CriarAsync(Guid clienteId, CancellationToken cancellationToken = default);
    Task<bool> AceitarAsync(string token, string? senha, Guid? usuarioAutenticadoId, CancellationToken cancellationToken = default);
}

public sealed record ConviteClienteCriado(string Token, DateTimeOffset ExpiraEm);
