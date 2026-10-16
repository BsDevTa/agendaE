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
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        if (!tenantContext.EstaAutenticado || tenantContext.UsuarioId is not Guid usuarioId || tenantContext.TenantId is not Guid tenantId)
            return Unauthorized();

        var identidade = await authenticationService.ObterIdentidadeAsync(usuarioId, tenantId, cancellationToken);
        if (identidade is null)
            return Unauthorized();

        return Ok(new AuthContextResponse(
            usuarioId,
            tenantId,
            tenantContext.UnidadeId,
            true,
            identidade.NomeUsuario,
            identidade.NomeTenant,
            identidade.TipoNegocio.ToString()));
    }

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

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("api")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        var resultado = await authenticationService.RenovarAsync(request.RefreshToken, cancellationToken);
        if (!resultado.Sucesso)
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Refresh token inválido.",
                Detail = "Não foi possível renovar a sessão."
            });

        return Ok(new LoginResponse(resultado.AccessToken!, resultado.RefreshToken!, resultado.ExpiraEm!.Value));
    }

    [HttpPost("revoke")]
    [AllowAnonymous]
    [EnableRateLimiting("api")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Revoke([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        await authenticationService.RevogarAsync(request.RefreshToken, cancellationToken);
        return NoContent();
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

public sealed class RefreshTokenRequest : IValidatableObject
{
    [Required]
    [StringLength(256, MinimumLength = 32)]
    public string RefreshToken { get; init; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(RefreshToken))
            yield return new ValidationResult("O refresh token é obrigatório.", [nameof(RefreshToken)]);
    }
}

public sealed record AuthContextResponse(
    Guid? UsuarioId,
    Guid? TenantId,
    Guid? UnidadeId,
    bool Autenticado,
    string NomeUsuario,
    string NomeTenant,
    string TipoNegocio);
