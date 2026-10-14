using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace AgendaE.Infraestrutura.Seguranca;

public sealed class JwtTokenAutenticacao(IConfiguration configuration) : ITokenAutenticacao
{
    public TokenAutenticacao Gerar(Usuario usuario, UsuarioTenant vinculo, Guid sessaoId)
    {
        if (sessaoId == Guid.Empty) throw new ArgumentException("A sessão é obrigatória.", nameof(sessaoId));
        var key = configuration["Authentication:Jwt:Key"];
        var issuer = configuration["Authentication:Jwt:Issuer"];
        var audience = configuration["Authentication:Jwt:Audience"];
        var minutesConfigurados = configuration["Authentication:Jwt:AccessTokenMinutes"];
        var minutesValidos = int.TryParse(minutesConfigurados, out var minutes);
        var diasRefreshConfigurados = configuration["Authentication:Jwt:RefreshTokenDays"];
        var diasRefreshValidos = int.TryParse(diasRefreshConfigurados, out var diasRefresh);
        if (string.IsNullOrWhiteSpace(key) || key == "CHANGE_ME_IN_DEVELOPMENT" || Encoding.UTF8.GetByteCount(key) < 32 ||
            string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience) || !minutesValidos || minutes <= 0 || !diasRefreshValidos || diasRefresh <= 0)
            throw new InvalidOperationException("Configuração Authentication:Jwt inválida ou insegura.");

        var expires = DateTimeOffset.UtcNow.AddMinutes(minutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new("tenant_id", vinculo.TenantId.ToString()),
            new("sid", sessaoId.ToString()),
            new("perfil", vinculo.Perfil.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        if (vinculo.UnidadeId.HasValue) claims.Add(new Claim("unidade_id", vinculo.UnidadeId.Value.ToString()));
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var jwt = new JwtSecurityToken(issuer, audience, claims, notBefore: DateTime.UtcNow, expires: expires.UtcDateTime, signingCredentials: credentials);
        return new(new JwtSecurityTokenHandler().WriteToken(jwt), expires, Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)), DateTimeOffset.UtcNow.AddDays(diasRefresh));
    }
}
