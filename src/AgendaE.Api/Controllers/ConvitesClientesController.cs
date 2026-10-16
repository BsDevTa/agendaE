using System.ComponentModel.DataAnnotations;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Infraestrutura.Seguranca;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AgendaE.Api.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class ConvitesClientesController(
    IConviteClienteService convites,
    IAutorizacaoPermissao autorizacao,
    ITenantContext tenantContext) : ControllerBase
{
    [HttpPost("clientes/{clienteId:guid}/convites")]
    [Authorize]
    [EnableRateLimiting("api")]
    [ProducesResponseType(typeof(ConviteClienteResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Criar(Guid clienteId, CancellationToken cancellationToken)
    {
        if (tenantContext.UsuarioId is not Guid usuarioId || tenantContext.TenantId is not Guid tenantId ||
            !await autorizacao.TemPermissaoAsync(usuarioId, tenantId, Permissoes.ClientesCriar, cancellationToken))
            return Forbid();

        var convite = await convites.CriarAsync(clienteId, cancellationToken);
        return convite is null
            ? NotFound()
            : StatusCode(StatusCodes.Status201Created, new ConviteClienteResponse(convite.Token, convite.ExpiraEm));
    }

    [HttpPost("convites-clientes/aceitar")]
    [AllowAnonymous]
    [EnableRateLimiting("api")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Aceitar([FromBody] AceitarConviteClienteRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(new ValidationProblemDetails(ModelState));

        var aceito = await convites.AceitarAsync(request.Token, request.Senha, tenantContext.UsuarioId, cancellationToken);
        return aceito
            ? NoContent()
            : BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Convite inválido ou expirado.",
                Detail = "Não foi possível aceitar o convite. Verifique o link e a conta autenticada."
            });
    }
}

public sealed record ConviteClienteResponse(string Token, DateTimeOffset ExpiraEm);

public sealed class AceitarConviteClienteRequest : IValidatableObject
{
    [Required]
    [StringLength(128, MinimumLength = 32)]
    public string Token { get; init; } = string.Empty;

    [StringLength(128, MinimumLength = 12)]
    public string? Senha { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Token))
            yield return new ValidationResult("O token é obrigatório.", [nameof(Token)]);
    }
}
