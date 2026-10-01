using System.ComponentModel.DataAnnotations;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using AgendaE.Infraestrutura.Seguranca;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaE.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/profissionais")]
public sealed class ProfissionaisController(
    IProfissionalService profissionais,
    IAutorizacaoPermissao autorizacao,
    ITenantContext tenantContext) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Lista profissionais do tenant autenticado. Requer bearer JWT.")]
    [ProducesResponseType(typeof(IReadOnlyList<ProfissionalResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.ProfissionaisVisualizar, cancellationToken))
            return Forbid();

        var resultado = await profissionais.ListarAsync(cancellationToken);
        return Ok(resultado.Select(Mapear));
    }

    [HttpGet("{id}")]
    [EndpointSummary("Obtém um profissional do tenant autenticado pelo ID. Requer bearer JWT.")]
    [ProducesResponseType(typeof(ProfissionalResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ObterPorId(Guid id, CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.ProfissionaisVisualizar, cancellationToken))
            return Forbid();

        var profissional = await profissionais.ObterPorIdAsync(id, cancellationToken);
        return profissional is null ? NotFound() : Ok(Mapear(profissional));
    }

    [HttpPost]
    [EndpointSummary("Cria um profissional no tenant autenticado. Requer bearer JWT.")]
    [ProducesResponseType(typeof(ProfissionalResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Criar([FromBody] ProfissionalRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        if (!await TemPermissaoAsync(Permissoes.ProfissionaisCriar, cancellationToken))
            return Forbid();

        var profissional = await profissionais.CriarAsync(request.Nome, request.UsuarioId, cancellationToken);
        return CreatedAtAction(nameof(ObterPorId), new { id = profissional.Id }, Mapear(profissional));
    }

    [HttpPut("{id}")]
    [EndpointSummary("Altera os dados de um profissional do tenant autenticado. Requer bearer JWT.")]
    [ProducesResponseType(typeof(ProfissionalResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Atualizar(Guid id, [FromBody] ProfissionalRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        if (!await TemPermissaoAsync(Permissoes.ProfissionaisAlterar, cancellationToken))
            return Forbid();

        var profissional = await profissionais.AtualizarAsync(id, request.Nome, request.UsuarioId, cancellationToken);
        return profissional is null ? NotFound() : Ok(Mapear(profissional));
    }

    [HttpPatch("{id}/status")]
    [EndpointSummary("Altera o status de um profissional do tenant autenticado. Requer bearer JWT.")]
    [ProducesResponseType(typeof(ProfissionalResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AlterarStatus(Guid id, [FromBody] ProfissionalStatusRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        if (!await TemPermissaoAsync(Permissoes.ProfissionaisAlterar, cancellationToken))
            return Forbid();

        var profissional = await profissionais.AlterarStatusAsync(id, request.Ativo!.Value, cancellationToken);
        return profissional is null ? NotFound() : Ok(Mapear(profissional));
    }

    [HttpGet("{id}/unidades")]
    [EndpointSummary("Lista unidades vinculadas ao profissional do tenant autenticado. Requer bearer JWT.")]
    [ProducesResponseType(typeof(IReadOnlyList<ProfissionalUnidadeResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListarUnidades(Guid id, CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.ProfissionaisVisualizar, cancellationToken))
            return Forbid();

        var profissional = await profissionais.ObterPorIdAsync(id, cancellationToken);
        if (profissional is null)
            return NotFound();

        var vinculos = await profissionais.ListarUnidadesAsync(id, cancellationToken);
        return Ok(vinculos.Select(Mapear));
    }

    [HttpPost("{id}/unidades/{unidadeId}")]
    [EndpointSummary("Cria o vínculo entre um profissional e uma unidade no mesmo tenant. Requer bearer JWT.")]
    [ProducesResponseType(typeof(ProfissionalUnidadeResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> VincularUnidade(Guid id, Guid unidadeId, CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.ProfissionaisAlterar, cancellationToken))
            return Forbid();

        var vinculo = await profissionais.VincularUnidadeAsync(id, unidadeId, cancellationToken);
        if (vinculo is null)
            return NotFound();

        return CreatedAtAction(nameof(ListarUnidades), new { id }, Mapear(vinculo));
    }

    [HttpDelete("{id}/unidades/{unidadeId}")]
    [EndpointSummary("Remove o vínculo entre um profissional e uma unidade do mesmo tenant. Requer bearer JWT.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RemoverVinculo(Guid id, Guid unidadeId, CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.ProfissionaisAlterar, cancellationToken))
            return Forbid();

        var removido = await profissionais.RemoverVinculoAsync(id, unidadeId, cancellationToken);
        return removido ? NoContent() : NotFound();
    }

    private async Task<bool> TemPermissaoAsync(string permissao, CancellationToken cancellationToken)
    {
        if (tenantContext.UsuarioId is not Guid usuarioId || tenantContext.TenantId is not Guid tenantId)
            return false;

        return await autorizacao.TemPermissaoAsync(usuarioId, tenantId, permissao, cancellationToken);
    }

    private static ProfissionalResponse Mapear(Profissional profissional) => new(
        profissional.Id,
        profissional.TenantId,
        profissional.Nome,
        profissional.UsuarioId,
        profissional.Ativo,
        profissional.CriadoEm,
        profissional.AtualizadoEm);

    private static ProfissionalUnidadeResponse Mapear(ProfissionalUnidade vinculo) => new(
        vinculo.Id,
        vinculo.TenantId,
        vinculo.ProfissionalId,
        vinculo.UnidadeId,
        vinculo.Ativo,
        vinculo.CriadoEm);
}

public sealed class ProfissionalRequest
{
    [Required]
    [StringLength(180)]
    public string Nome { get; init; } = string.Empty;

    public Guid? UsuarioId { get; init; }
}

public sealed class ProfissionalStatusRequest
{
    [Required]
    public bool? Ativo { get; init; }
}

public sealed record ProfissionalResponse(
    Guid Id,
    Guid TenantId,
    string Nome,
    Guid? UsuarioId,
    bool Ativo,
    DateTimeOffset CriadoEm,
    DateTimeOffset? AtualizadoEm);

public sealed record ProfissionalUnidadeResponse(
    Guid Id,
    Guid TenantId,
    Guid ProfissionalId,
    Guid UnidadeId,
    bool Ativo,
    DateTimeOffset CriadoEm);
