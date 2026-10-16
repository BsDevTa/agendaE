using System.ComponentModel.DataAnnotations;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using AgendaE.Infraestrutura.Seguranca;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaE.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/clientes")]
public sealed class ClientesController(
    IClienteService clientes,
    IAutorizacaoPermissao autorizacao,
    ITenantContext tenantContext) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Lista clientes do tenant autenticado. Requer bearer JWT.")]
    [ProducesResponseType(typeof(IReadOnlyList<ClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.ClientesVisualizar, cancellationToken))
            return Forbid();

        var resultado = await clientes.ListarAsync(cancellationToken);
        return Ok(resultado.Select(Mapear));
    }

    [HttpGet("{id}")]
    [EndpointSummary("Obtém um cliente do tenant autenticado pelo ID. Requer bearer JWT.")]
    [ProducesResponseType(typeof(ClienteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ObterPorId(Guid id, CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.ClientesVisualizar, cancellationToken))
            return Forbid();

        var cliente = await clientes.ObterPorIdAsync(id, cancellationToken);
        return cliente is null ? NotFound() : Ok(Mapear(cliente));
    }

    [HttpPost]
    [EndpointSummary("Cria um cliente no tenant autenticado. Requer bearer JWT.")]
    [ProducesResponseType(typeof(ClienteResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Criar([FromBody] ClienteRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        if (!await TemPermissaoAsync(Permissoes.ClientesCriar, cancellationToken))
            return Forbid();

        var cliente = await clientes.CriarAsync(request.Nome, request.Email, request.Telefone, request.Documento, cancellationToken);
        return CreatedAtAction(nameof(ObterPorId), new { id = cliente.Id }, Mapear(cliente));
    }

    [HttpPut("{id}")]
    [EndpointSummary("Altera os dados de um cliente do tenant autenticado. Requer bearer JWT.")]
    [ProducesResponseType(typeof(ClienteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Atualizar(Guid id, [FromBody] ClienteRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        if (!await TemPermissaoAsync(Permissoes.ClientesAlterar, cancellationToken))
            return Forbid();

        var cliente = await clientes.AtualizarAsync(id, request.Nome, request.Email, request.Telefone, request.Documento, cancellationToken);
        return cliente is null ? NotFound() : Ok(Mapear(cliente));
    }

    [HttpPatch("{id}/status")]
    [EndpointSummary("Altera o status de um cliente do tenant autenticado. Requer bearer JWT.")]
    [ProducesResponseType(typeof(ClienteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AlterarStatus(Guid id, [FromBody] ClienteStatusRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        if (!await TemPermissaoAsync(Permissoes.ClientesAlterar, cancellationToken))
            return Forbid();

        var cliente = await clientes.AlterarStatusAsync(id, request.Ativo!.Value, cancellationToken);
        return cliente is null ? NotFound() : Ok(Mapear(cliente));
    }

    private async Task<bool> TemPermissaoAsync(string permissao, CancellationToken cancellationToken)
    {
        if (tenantContext.UsuarioId is not Guid usuarioId || tenantContext.TenantId is not Guid tenantId)
            return false;

        return await autorizacao.TemPermissaoAsync(usuarioId, tenantId, permissao, cancellationToken);
    }

    private static ClienteResponse Mapear(Cliente cliente) => new(
        cliente.Id,
        cliente.TenantId,
        cliente.Nome,
        cliente.Email,
        cliente.Telefone,
        cliente.Documento,
        cliente.Ativo,
        cliente.UsuarioId.HasValue,
        cliente.CriadoEm,
        cliente.AtualizadoEm);
}

public sealed class ClienteRequest
{
    [Required]
    public string Nome { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string? Telefone { get; init; }
    public string? Documento { get; init; }
}

public sealed class ClienteStatusRequest
{
    [Required]
    public bool? Ativo { get; init; }
}

public sealed record ClienteResponse(
    Guid Id,
    Guid TenantId,
    string Nome,
    string? Email,
    string? Telefone,
    string? Documento,
    bool Ativo,
    bool ContaVinculada,
    DateTimeOffset CriadoEm,
    DateTimeOffset? AtualizadoEm);
