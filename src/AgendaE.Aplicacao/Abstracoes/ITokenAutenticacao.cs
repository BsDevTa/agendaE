using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public sealed record TokenAutenticacao(string AccessToken, DateTimeOffset ExpiraEm, string RefreshToken);

public interface ITokenAutenticacao
{
    TokenAutenticacao Gerar(Usuario usuario, UsuarioTenant vinculo);
}

public interface IRefreshTokenRepositorio
{
    Task SalvarAsync(Guid usuarioId, Guid tenantId, string tokenHash, DateTimeOffset expiraEm, CancellationToken cancellationToken = default);
    Task<bool> ConsumirAsync(string tokenHash, CancellationToken cancellationToken = default);
}
