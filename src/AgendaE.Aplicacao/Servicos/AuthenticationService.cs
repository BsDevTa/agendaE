using AgendaE.Aplicacao.Abstracoes;

namespace AgendaE.Aplicacao.Servicos;

public sealed class AuthenticationService(IUsuarioAutenticacaoRepositorio usuarios, IHashSenha hashSenha, ITokenAutenticacao tokens) : IAuthenticationService
{
    public async Task<ResultadoAutenticacao> AutenticarAsync(string email, string senha, Guid tenantId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(senha) || tenantId == Guid.Empty)
            return new(false);

        var resultado = await usuarios.ObterPorEmailETenantAsync(email.Trim().ToLowerInvariant(), tenantId, cancellationToken);
        if (resultado is not { } encontrado || !encontrado.Usuario.Ativo || !encontrado.Vinculo.Ativo || !encontrado.TenantAtivo ||
            string.IsNullOrWhiteSpace(encontrado.Usuario.SenhaHash) || !hashSenha.Verificar(senha, encontrado.Usuario.SenhaHash))
            return new(false);

        var token = tokens.Gerar(encontrado.Usuario, encontrado.Vinculo);
        return new(true, token.AccessToken, token.RefreshToken, token.ExpiraEm);
    }
}
