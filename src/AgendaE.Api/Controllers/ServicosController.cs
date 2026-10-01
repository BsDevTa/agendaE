using System.ComponentModel.DataAnnotations;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using AgendaE.Infraestrutura.Seguranca;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaE.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/servicos")]
public sealed class ServicosController(
    IServicoService servicos,
    IAutorizacaoPermissao autorizacao,
    ITenantContext tenantContext) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Lista serviços do tenant autenticado. Requer bearer JWT.")]
    [ProducesResponseType(typeof(IReadOnlyList<ServicoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.ServicosVisualizar, cancellationToken))
            return Forbid();

        var resultado = await servicos.ListarAsync(cancellationToken);
        return Ok(resultado.Select(Mapear));
    }

    [HttpGet("{id}")]
    [EndpointSummary("Obtém um serviço do tenant autenticado pelo ID. Requer bearer JWT.")]
    [ProducesResponseType(typeof(ServicoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ObterPorId(Guid id, CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.ServicosVisualizar, cancellationToken))
            return Forbid();

        var servico = await servicos.ObterPorIdAsync(id, cancellationToken);
        return servico is null ? NotFound() : Ok(Mapear(servico));
    }

    [HttpPost]
    [EndpointSummary("Cria um serviço no tenant autenticado. Requer bearer JWT.")]
    [ProducesResponseType(typeof(ServicoResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Criar([FromBody] ServicoRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        if (!await TemPermissaoAsync(Permissoes.ServicosCriar, cancellationToken))
            return Forbid();

        var servico = await servicos.CriarAsync(
            request.Nome,
            request.Descricao,
            request.DuracaoMinutos!.Value,
            request.Preco!.Value,
            cancellationToken);
        return CreatedAtAction(nameof(ObterPorId), new { id = servico.Id }, Mapear(servico));
    }

    [HttpPut("{id}")]
    [EndpointSummary("Altera os dados de um serviço do tenant autenticado. Requer bearer JWT.")]
    [ProducesResponseType(typeof(ServicoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Atualizar(Guid id, [FromBody] ServicoRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        if (!await TemPermissaoAsync(Permissoes.ServicosAlterar, cancellationToken))
            return Forbid();

        var servico = await servicos.AtualizarAsync(
            id,
            request.Nome,
            request.Descricao,
            request.DuracaoMinutos!.Value,
            request.Preco!.Value,
            cancellationToken);
        return servico is null ? NotFound() : Ok(Mapear(servico));
    }

    [HttpPatch("{id}/status")]
    [EndpointSummary("Altera o status de um serviço do tenant autenticado. Requer bearer JWT.")]
    [ProducesResponseType(typeof(ServicoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AlterarStatus(Guid id, [FromBody] ServicoStatusRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        if (!await TemPermissaoAsync(Permissoes.ServicosAlterar, cancellationToken))
            return Forbid();

        var servico = await servicos.AlterarStatusAsync(id, request.Ativo!.Value, cancellationToken);
        return servico is null ? NotFound() : Ok(Mapear(servico));
    }

    private async Task<bool> TemPermissaoAsync(string permissao, CancellationToken cancellationToken)
    {
        if (tenantContext.UsuarioId is not Guid usuarioId || tenantContext.TenantId is not Guid tenantId)
            return false;

        return await autorizacao.TemPermissaoAsync(usuarioId, tenantId, permissao, cancellationToken);
    }

    private static ServicoResponse Mapear(Servico servico) => new(
        servico.Id,
        servico.TenantId,
        servico.Nome,
        servico.Descricao,
        servico.DuracaoMinutos,
        servico.Preco,
        servico.Ativo,
        servico.CriadoEm,
        servico.AtualizadoEm);
}

public sealed class ServicoRequest
{
    [Required]
    [StringLength(180)]
    public string Nome { get; init; } = string.Empty;

    [StringLength(1000)]
    public string? Descricao { get; init; }

    [Required]
    [Range(1, int.MaxValue)]
    public int? DuracaoMinutos { get; init; }

    [Required]
    [Range(0d, 99999999.99d)]
    public decimal? Preco { get; init; }
}

public sealed class ServicoStatusRequest
{
    [Required]
    public bool? Ativo { get; init; }
}

public sealed record ServicoResponse(
    Guid Id,
    Guid TenantId,
    string Nome,
    string? Descricao,
    int DuracaoMinutos,
    decimal Preco,
    bool Ativo,
    DateTimeOffset CriadoEm,
    DateTimeOffset? AtualizadoEm);
