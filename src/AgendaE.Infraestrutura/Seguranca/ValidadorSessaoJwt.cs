using System.Security.Claims;
using AgendaE.Aplicacao.Abstracoes;

namespace AgendaE.Infraestrutura.Seguranca;

public sealed class ValidadorSessaoJwt(IRefreshTokenRepositorio refreshTokens)
{
    public async Task<bool> ValidarAsync(ClaimsPrincipal? principal, CancellationToken cancellationToken = default)
    {
        if (principal is null ||
            !Guid.TryParse(principal.FindFirst("sid")?.Value, out var sessaoId) || sessaoId == Guid.Empty ||
            !Guid.TryParse(principal.FindFirst("tenant_id")?.Value, out var tenantId) || tenantId == Guid.Empty)
            return false;

        var usuarioClaim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? principal.FindFirst("sub")?.Value;
        if (!Guid.TryParse(usuarioClaim, out var usuarioId) || usuarioId == Guid.Empty)
            return false;

        try
        {
            return await refreshTokens.SessaoAtivaAsync(sessaoId, usuarioId, tenantId, cancellationToken);
        }
        catch
        {
            return false;
        }
    }
}
