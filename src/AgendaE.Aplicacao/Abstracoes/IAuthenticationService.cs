namespace AgendaE.Aplicacao.Abstracoes;

public sealed record ResultadoAutenticacao(bool Sucesso, string? AccessToken = null, string? RefreshToken = null, DateTimeOffset? ExpiraEm = null);

public interface IAuthenticationService
{
    Task<ResultadoAutenticacao> AutenticarAsync(string email, string senha, Guid tenantId, CancellationToken cancellationToken = default);
    Task<ResultadoAutenticacao> RenovarAsync(string refreshToken, CancellationToken cancellationToken = default);
    Task<bool> RevogarAsync(string refreshToken, CancellationToken cancellationToken = default);
}
