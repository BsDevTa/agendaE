using System.ComponentModel.DataAnnotations;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using AgendaE.Infraestrutura.Seguranca;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaE.Api.Controllers;

[ApiController]
[Authorize]
public sealed class DisponibilidadeAgendaController(
    IDisponibilidadeProfissionalService disponibilidade,
    IAutorizacaoPermissao autorizacao,
    ITenantContext tenantContext) : ControllerBase
{
    [HttpGet("/api/v1/profissionais/{id}/disponibilidades")]
    public async Task<IActionResult> ListarDisponibilidades(Guid id, CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.ProfissionaisVisualizar, cancellationToken))
            return Forbid();

        var resultado = await disponibilidade.ListarAsync(id, cancellationToken);
        return resultado is null ? NotFound() : Ok(resultado.Select(Mapear));
    }

    [HttpPut("/api/v1/profissionais/{id}/disponibilidades")]
    public async Task<IActionResult> AtualizarDisponibilidades(Guid id, [FromBody] IReadOnlyList<DisponibilidadeProfissionalRequest> request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        if (!await TemPermissaoAsync(Permissoes.ProfissionaisAlterar, cancellationToken))
            return Forbid();

        try
        {
            var resultado = await disponibilidade.SubstituirAsync(
                id,
                request.Select(x => new DisponibilidadeProfissionalRequestData(x.UnidadeId, x.DiaSemana, x.Inicio, x.Fim)).ToList(),
                cancellationToken);
            return resultado is null ? NotFound() : Ok(resultado.Select(Mapear));
        }
        catch (ArgumentException exception)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: exception.Message);
        }
    }

    [HttpGet("/api/v1/unidades/{unidadeId}/bloqueios")]
    public async Task<IActionResult> ListarBloqueios(Guid unidadeId, CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.UnidadesVisualizar, cancellationToken))
            return Forbid();

        var resultado = await disponibilidade.ListarBloqueiosAsync(unidadeId, cancellationToken);
        return resultado is null ? NotFound() : Ok(resultado.Select(Mapear));
    }

    [HttpPost("/api/v1/unidades/{unidadeId}/bloqueios")]
    public async Task<IActionResult> CriarBloqueio(Guid unidadeId, [FromBody] BloqueioAgendaRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        if (!await TemPermissaoAsync(Permissoes.UnidadesAlterar, cancellationToken))
            return Forbid();

        try
        {
            var bloqueio = await disponibilidade.CriarBloqueioAsync(unidadeId, request.Inicio, request.Fim, request.ProfissionalId, request.Descricao, cancellationToken);
            return bloqueio is null ? NotFound() : Created($"/api/v1/unidades/{unidadeId}/bloqueios/{bloqueio.Id}", Mapear(bloqueio));
        }
        catch (ArgumentException exception)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: exception.Message);
        }
    }

    [HttpDelete("/api/v1/unidades/{unidadeId}/bloqueios/{id}")]
    public async Task<IActionResult> RemoverBloqueio(Guid unidadeId, Guid id, CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.UnidadesAlterar, cancellationToken))
            return Forbid();

        return await disponibilidade.RemoverBloqueioAsync(unidadeId, id, cancellationToken)
            ? NoContent()
            : NotFound();
    }

    [HttpGet("/api/v1/profissionais/{id}/indisponibilidades")]
    public async Task<IActionResult> ListarIndisponibilidades(Guid id, CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.ProfissionaisVisualizar, cancellationToken))
            return Forbid();

        var resultado = await disponibilidade.ListarIndisponibilidadesAsync(id, cancellationToken);
        return resultado is null ? NotFound() : Ok(resultado.Select(Mapear));
    }

    [HttpPost("/api/v1/profissionais/{id}/indisponibilidades")]
    public async Task<IActionResult> CriarIndisponibilidade(Guid id, [FromBody] IndisponibilidadeProfissionalRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        if (!await TemPermissaoAsync(Permissoes.ProfissionaisAlterar, cancellationToken))
            return Forbid();

        try
        {
            var resultado = await disponibilidade.CriarIndisponibilidadeAsync(id, request.Inicio, request.Fim, request.Tipo, request.Descricao, cancellationToken);
            return resultado is null ? NotFound() : Created($"/api/v1/profissionais/{id}/indisponibilidades/{resultado.Id}", Mapear(resultado));
        }
        catch (ArgumentException exception)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: exception.Message);
        }
    }

    [HttpDelete("/api/v1/profissionais/{id}/indisponibilidades/{indisponibilidadeId}")]
    public async Task<IActionResult> RemoverIndisponibilidade(Guid id, Guid indisponibilidadeId, CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.ProfissionaisAlterar, cancellationToken))
            return Forbid();

        return await disponibilidade.RemoverIndisponibilidadeAsync(id, indisponibilidadeId, cancellationToken)
            ? NoContent()
            : NotFound();
    }

    private async Task<bool> TemPermissaoAsync(string permissao, CancellationToken cancellationToken)
    {
        if (tenantContext.UsuarioId is not Guid usuarioId || tenantContext.TenantId is not Guid tenantId)
            return false;

        return await autorizacao.TemPermissaoAsync(usuarioId, tenantId, permissao, cancellationToken);
    }

    private static DisponibilidadeProfissionalResponse Mapear(DisponibilidadeProfissional item) => new(item.Id, item.TenantId, item.ProfissionalId, item.UnidadeId, item.DiaSemana, item.Inicio, item.Fim, item.Ativo, item.CriadoEm);
    private static BloqueioAgendaResponse Mapear(BloqueioAgenda item) => new(item.Id, item.TenantId, item.UnidadeId, item.ProfissionalId, item.Inicio, item.Fim, item.Descricao, item.Ativo, item.CriadoEm);
    private static IndisponibilidadeProfissionalResponse Mapear(IndisponibilidadeProfissional item) => new(item.Id, item.TenantId, item.ProfissionalId, item.Inicio, item.Fim, item.Tipo, item.Descricao, item.Ativo, item.CriadoEm);
}

public sealed class DisponibilidadeProfissionalRequest
{
    [Required]
    public Guid UnidadeId { get; init; }
    public DayOfWeek DiaSemana { get; init; }
    public TimeOnly Inicio { get; init; }
    public TimeOnly Fim { get; init; }
}

public sealed class BloqueioAgendaRequest
{
    public DateTimeOffset Inicio { get; init; }
    public DateTimeOffset Fim { get; init; }
    public Guid? ProfissionalId { get; init; }
    [StringLength(500)]
    public string? Descricao { get; init; }
}

public sealed class IndisponibilidadeProfissionalRequest
{
    public DateTimeOffset Inicio { get; init; }
    public DateTimeOffset Fim { get; init; }
    public TipoIndisponibilidadeProfissional Tipo { get; init; }
    [StringLength(500)]
    public string? Descricao { get; init; }
}

public sealed record DisponibilidadeProfissionalResponse(Guid Id, Guid TenantId, Guid ProfissionalId, Guid UnidadeId, DayOfWeek DiaSemana, TimeOnly Inicio, TimeOnly Fim, bool Ativo, DateTimeOffset CriadoEm);
public sealed record BloqueioAgendaResponse(Guid Id, Guid TenantId, Guid UnidadeId, Guid? ProfissionalId, DateTimeOffset Inicio, DateTimeOffset Fim, string? Descricao, bool Ativo, DateTimeOffset CriadoEm);
public sealed record IndisponibilidadeProfissionalResponse(Guid Id, Guid TenantId, Guid ProfissionalId, DateTimeOffset Inicio, DateTimeOffset Fim, TipoIndisponibilidadeProfissional Tipo, string? Descricao, bool Ativo, DateTimeOffset CriadoEm);
