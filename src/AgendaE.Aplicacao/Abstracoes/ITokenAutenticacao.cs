using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public sealed record TokenAutenticacao(string AccessToken, DateTimeOffset ExpiraEm, string RefreshToken, DateTimeOffset RefreshTokenExpiraEm);

public interface ITokenAutenticacao
{
    TokenAutenticacao Gerar(Usuario usuario, UsuarioTenant vinculo, Guid sessaoId);
}

public interface IRefreshTokenRepositorio
{
    Task SalvarAsync(Guid usuarioId, Guid tenantId, Guid sessaoId, string tokenHash, DateTimeOffset expiraEm, CancellationToken cancellationToken = default);
    Task<(Usuario Usuario, UsuarioTenant Vinculo, Guid SessaoId)?> ObterSessaoValidaAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task<bool> RotacionarAsync(string tokenHashAtual, string novoTokenHash, DateTimeOffset novaExpiracao, CancellationToken cancellationToken = default);
    Task<bool> RevogarSessaoAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task<bool> SessaoAtivaAsync(Guid sessaoId, Guid usuarioId, Guid tenantId, CancellationToken cancellationToken = default);
}
