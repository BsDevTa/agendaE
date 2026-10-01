using System.ComponentModel.DataAnnotations;
using AgendaE.Aplicacao.Abstracoes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AgendaE.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(IAuthenticationService authenticationService, ITenantContext tenantContext) : ControllerBase
{
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(AuthContextResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<AuthContextResponse> Me() => Ok(new AuthContextResponse(
        tenantContext.UsuarioId,
        tenantContext.TenantId,
        tenantContext.UnidadeId,
        tenantContext.EstaAutenticado));

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("api")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        var resultado = await authenticationService.AutenticarAsync(
            request.Email,
            request.Senha,
            request.TenantId,
            cancellationToken);

        if (!resultado.Sucesso)
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Autenticação inválida.",
                Detail = "Não foi possível autenticar com os dados informados."
            });

        return Ok(new LoginResponse(resultado.AccessToken!, resultado.RefreshToken!, resultado.ExpiraEm!.Value));
    }
}

public sealed class LoginRequest : IValidatableObject
{
    [Required]
    [EmailAddress]
    public string Email { get; init; } = string.Empty;

    [Required]
    public string Senha { get; init; } = string.Empty;

    [Required]
    public Guid TenantId { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (TenantId == Guid.Empty)
            yield return new ValidationResult("O tenantId é obrigatório.", [nameof(TenantId)]);
    }
}

public sealed record LoginResponse(string AccessToken, string RefreshToken, DateTimeOffset ExpiraEm);

public sealed record AuthContextResponse(Guid? UsuarioId, Guid? TenantId, Guid? UnidadeId, bool Autenticado);
