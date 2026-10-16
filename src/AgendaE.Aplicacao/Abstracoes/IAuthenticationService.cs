using AgendaE.Dominio.Enums;

namespace AgendaE.Aplicacao.Abstracoes;

public sealed record ResultadoAutenticacao(bool Sucesso, string? AccessToken = null, string? RefreshToken = null, DateTimeOffset? ExpiraEm = null);
public sealed record DadosIdentidadeAutenticada(string NomeUsuario, string NomeTenant, TipoNegocio TipoNegocio);

public interface IAuthenticationService
{
    Task<ResultadoAutenticacao> AutenticarAsync(string email, string senha, Guid tenantId, CancellationToken cancellationToken = default);
    Task<DadosIdentidadeAutenticada?> ObterIdentidadeAsync(Guid usuarioId, Guid tenantId, CancellationToken cancellationToken = default);
    Task<ResultadoAutenticacao> RenovarAsync(string refreshToken, CancellationToken cancellationToken = default);
    Task<bool> RevogarAsync(string refreshToken, CancellationToken cancellationToken = default);
}
