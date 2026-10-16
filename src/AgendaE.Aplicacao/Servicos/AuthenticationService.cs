using System.Security.Cryptography;
using System.Text;
using AgendaE.Aplicacao.Abstracoes;

namespace AgendaE.Aplicacao.Servicos;

public sealed class AuthenticationService(IUsuarioAutenticacaoRepositorio usuarios, IHashSenha hashSenha, ITokenAutenticacao tokens, IRefreshTokenRepositorio refreshTokens) : IAuthenticationService
{
    public Task<DadosIdentidadeAutenticada?> ObterIdentidadeAsync(Guid usuarioId, Guid tenantId, CancellationToken cancellationToken = default) =>
        usuarioId == Guid.Empty || tenantId == Guid.Empty
            ? Task.FromResult<DadosIdentidadeAutenticada?>(null)
            : usuarios.ObterIdentidadeAsync(usuarioId, tenantId, cancellationToken);

    public async Task<ResultadoAutenticacao> AutenticarAsync(string email, string senha, Guid tenantId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(senha) || tenantId == Guid.Empty)
            return new(false);

        var resultado = await usuarios.ObterPorEmailETenantAsync(email.Trim().ToLowerInvariant(), tenantId, cancellationToken);
        if (resultado is not { } encontrado || !encontrado.Usuario.Ativo || !encontrado.Vinculo.Ativo || !encontrado.TenantAtivo ||
            string.IsNullOrWhiteSpace(encontrado.Usuario.SenhaHash) || !hashSenha.Verificar(senha, encontrado.Usuario.SenhaHash))
            return new(false);

        var sessaoId = Guid.NewGuid();
        var token = tokens.Gerar(encontrado.Usuario, encontrado.Vinculo, sessaoId);
        await refreshTokens.SalvarAsync(encontrado.Usuario.Id, encontrado.Vinculo.TenantId, sessaoId, Hash(token.RefreshToken), token.RefreshTokenExpiraEm, cancellationToken);
        return new(true, token.AccessToken, token.RefreshToken, token.ExpiraEm);
    }

    public async Task<ResultadoAutenticacao> RenovarAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return new(false);
        var tokenHash = Hash(refreshToken);
        var sessao = await refreshTokens.ObterSessaoValidaAsync(tokenHash, cancellationToken);
        if (sessao is not { } encontrada) return new(false);

        var novoPar = tokens.Gerar(encontrada.Usuario, encontrada.Vinculo, encontrada.SessaoId);
        var rotacionado = await refreshTokens.RotacionarAsync(tokenHash, Hash(novoPar.RefreshToken), novoPar.RefreshTokenExpiraEm, cancellationToken);
        return rotacionado
            ? new(true, novoPar.AccessToken, novoPar.RefreshToken, novoPar.ExpiraEm)
            : new(false);
    }

    public Task<bool> RevogarAsync(string refreshToken, CancellationToken cancellationToken = default) =>
        string.IsNullOrWhiteSpace(refreshToken)
            ? Task.FromResult(false)
            : refreshTokens.RevogarSessaoAsync(Hash(refreshToken), cancellationToken);

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
