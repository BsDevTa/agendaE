using System.ComponentModel.DataAnnotations;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Aplicacao.Servicos;
using AgendaE.Dominio.Entidades;
using AgendaE.Infraestrutura.Seguranca;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaE.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/agendamentos")]
public sealed class AgendamentosController(
    IAgendamentoService agendamentos,
    IAutorizacaoPermissao autorizacao,
    ITenantContext tenantContext) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AgendamentoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.AgendaVisualizar, cancellationToken))
            return Forbid();

        var resultado = await agendamentos.ListarAsync(cancellationToken);
        return Ok(resultado.Select(Mapear));
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(AgendamentoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ObterPorId(Guid id, CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.AgendaVisualizar, cancellationToken))
            return Forbid();

        var agendamento = await agendamentos.ObterPorIdAsync(id, cancellationToken);
        return agendamento is null ? NotFound() : Ok(Mapear(agendamento));
    }

    [HttpPost]
    [ProducesResponseType(typeof(AgendamentoResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Criar([FromBody] CriarAgendamentoRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        if (!await TemPermissaoAsync(Permissoes.AgendaCriar, cancellationToken))
            return Forbid();

        try
        {
            var agendamento = await agendamentos.CriarAsync(
                request.UnidadeId,
                request.ProfissionalId,
                request.ClienteId,
                request.ServicoId,
                request.Inicio,
                cancellationToken);

            if (agendamento is null)
                return NotFound();

            return CreatedAtAction(nameof(ObterPorId), new { id = agendamento.Id }, Mapear(agendamento));
        }
        catch (HorarioIndisponivelException exception)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Detail = exception.Message
            });
        }
        catch (InvalidOperationException exception)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: exception.Message);
        }
    }

    [HttpPatch("{id}/cancelar")]
    [ProducesResponseType(typeof(AgendamentoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Cancelar(Guid id, CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.AgendaAlterar, cancellationToken))
            return Forbid();

        try
        {
            var agendamento = await agendamentos.CancelarAsync(id, cancellationToken);
            return agendamento is null ? NotFound() : Ok(Mapear(agendamento));
        }
        catch (InvalidOperationException exception)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: exception.Message);
        }
    }

    [HttpPatch("{id}/concluir")]
    [ProducesResponseType(typeof(AgendamentoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Concluir(Guid id, CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.AgendaAlterar, cancellationToken))
            return Forbid();

        try
        {
            var agendamento = await agendamentos.ConcluirAsync(id, cancellationToken);
            return agendamento is null ? NotFound() : Ok(Mapear(agendamento));
        }
        catch (InvalidOperationException exception)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: exception.Message);
        }
    }

    private async Task<bool> TemPermissaoAsync(string permissao, CancellationToken cancellationToken)
    {
        if (tenantContext.UsuarioId is not Guid usuarioId || tenantContext.TenantId is not Guid tenantId)
            return false;

        return await autorizacao.TemPermissaoAsync(usuarioId, tenantId, permissao, cancellationToken);
    }

    private static AgendamentoResponse Mapear(Agendamento agendamento) => new(
        agendamento.Id,
        agendamento.TenantId,
        agendamento.UnidadeId,
        agendamento.ProfissionalId,
        agendamento.ClienteId,
        agendamento.ServicoId,
        agendamento.Inicio,
        agendamento.Fim,
        agendamento.Status,
        agendamento.CriadoEm,
        agendamento.AtualizadoEm,
        agendamento.Cliente?.Nome,
        agendamento.Profissional?.Nome,
        agendamento.Servico?.Nome,
        agendamento.Unidade?.Nome,
        agendamento.Unidade?.FusoHorario);
}

public sealed class CriarAgendamentoRequest
{
    [Required]
    public Guid UnidadeId { get; init; }

    [Required]
    public Guid ProfissionalId { get; init; }

    [Required]
    public Guid ClienteId { get; init; }

    [Required]
    public Guid ServicoId { get; init; }

    [Required]
    public DateTimeOffset Inicio { get; init; }
}

public sealed record AgendamentoResponse(
    Guid Id,
    Guid TenantId,
    Guid UnidadeId,
    Guid ProfissionalId,
    Guid ClienteId,
    Guid ServicoId,
    DateTimeOffset Inicio,
    DateTimeOffset Fim,
    StatusAgendamento Status,
    DateTimeOffset CriadoEm,
    DateTimeOffset? AtualizadoEm,
    string? ClienteNome = null,
    string? ProfissionalNome = null,
    string? ServicoNome = null,
    string? UnidadeNome = null,
    string? UnidadeFusoHorario = null);
