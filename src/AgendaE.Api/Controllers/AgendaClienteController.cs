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
[Route("api/v1/cliente/agenda")]
public sealed class AgendaClienteController(IAgendaClienteService agenda, IAutorizacaoPermissao autorizacao, ITenantContext contexto) : ControllerBase
{
    [HttpGet("servicos")]
    public async Task<IActionResult> Servicos(CancellationToken ct)
    {
        if (!await TemPermissaoAsync(Permissoes.ClienteCatalogoVisualizar, ct)) return Forbid();
        var itens = await agenda.ListarServicosAsync(ct);
        return itens is null ? NotFound() : Ok(itens.Select(x => new ServicoClienteResponse(x.Id, x.Nome, x.Descricao, x.DuracaoMinutos, x.Preco)));
    }

    [HttpGet("unidades")]
    public async Task<IActionResult> Unidades(CancellationToken ct)
    {
        if (!await TemPermissaoAsync(Permissoes.ClienteCatalogoVisualizar, ct)) return Forbid();
        var itens = await agenda.ListarUnidadesAsync(ct);
        return itens is null ? NotFound() : Ok(itens.Select(x => new UnidadeClienteResponse(x.Id, x.Nome, x.FusoHorario)));
    }

    [HttpGet("unidades/{unidadeId:guid}/profissionais")]
    public async Task<IActionResult> Profissionais(Guid unidadeId, CancellationToken ct)
    {
        if (!await TemPermissaoAsync(Permissoes.ClienteCatalogoVisualizar, ct)) return Forbid();
        var itens = await agenda.ListarProfissionaisAsync(unidadeId, ct);
        return itens is null ? NotFound() : Ok(itens.Select(x => new ProfissionalClienteResponse(x.Id, x.Nome)));
    }

    [HttpGet("horarios")]
    public async Task<IActionResult> Horarios([FromQuery] HorariosClienteRequest request, CancellationToken ct)
    {
        if (!await TemPermissaoAsync(Permissoes.ClienteDisponibilidadeVisualizar, ct)) return Forbid();
        if (request.UnidadeId == Guid.Empty || request.ServicoId == Guid.Empty || request.ProfissionalId == Guid.Empty || request.Data == default)
            return BadRequest(new ProblemDetails { Status = 400, Detail = "Unidade, serviço e profissional são obrigatórios." });
        var resultado = await agenda.ListarHorariosAsync(request.UnidadeId, request.ServicoId, request.ProfissionalId, request.Data, ct);
        return resultado is null ? NotFound() : Ok(resultado);
    }

    [HttpGet("agendamentos")]
    public async Task<IActionResult> Agendamentos(CancellationToken ct)
    {
        if (!await TemPermissaoAsync(Permissoes.ClienteAgendamentosVisualizar, ct)) return Forbid();
        var itens = await agenda.ListarAgendamentosAsync(ct);
        return itens is null ? NotFound() : Ok(itens.Select(Mapear));
    }

    [HttpPost("agendamentos")]
    public async Task<IActionResult> Criar([FromBody] CriarAgendamentoClienteRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest(new ValidationProblemDetails(ModelState));
        if (!await TemPermissaoAsync(Permissoes.ClienteAgendamentosCriar, ct)) return Forbid();
        if (request.UnidadeId == Guid.Empty || request.ServicoId == Guid.Empty || request.ProfissionalId == Guid.Empty || request.Inicio == default)
            return BadRequest(new ProblemDetails { Status = 400, Detail = "Unidade, serviço, profissional e horário são obrigatórios." });
        try
        {
            var item = await agenda.CriarAsync(request.UnidadeId, request.ServicoId, request.ProfissionalId, request.Inicio, ct);
            return item is null ? NotFound() : Created($"/api/v1/cliente/agenda/agendamentos/{item.Id}", Mapear(item));
        }
        catch (HorarioIndisponivelException ex)
        {
            return Conflict(new ProblemDetails { Status = 409, Detail = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Problem(statusCode: 400, detail: ex.Message);
        }
    }

    [HttpPatch("agendamentos/{id:guid}/cancelar")]
    public async Task<IActionResult> Cancelar(Guid id, CancellationToken ct)
    {
        if (!await TemPermissaoAsync(Permissoes.ClienteAgendamentosCancelar, ct)) return Forbid();
        try
        {
            var item = await agenda.CancelarAsync(id, ct);
            return item is null ? NotFound() : Ok(Mapear(item));
        }
        catch (InvalidOperationException ex)
        {
            return Problem(statusCode: 400, detail: ex.Message);
        }
    }

    [HttpGet("/api/v1/agenda/configuracao/intervalo")]
    public async Task<IActionResult> ObterIntervalo(CancellationToken ct)
    {
        if (!await TemPermissaoAsync(Permissoes.AgendaConfiguracaoAlterar, ct)) return Forbid();
        var minutos = await agenda.ObterIntervaloAsync(ct);
        return minutos is null ? NotFound() : Ok(new IntervaloAgendaResponse(minutos.Value));
    }

    [HttpPut("/api/v1/agenda/configuracao/intervalo")]
    public async Task<IActionResult> AtualizarIntervalo([FromBody] AtualizarIntervaloAgendaRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest(new ValidationProblemDetails(ModelState));
        if (!await TemPermissaoAsync(Permissoes.AgendaConfiguracaoAlterar, ct)) return Forbid();
        if (!Tenant.IntervaloAgendamentoValido(request.Minutos))
            return BadRequest(new ProblemDetails { Status = 400, Detail = "O intervalo deve ser 5, 10, 12, 15, 20, 30 ou 60 minutos." });
        try
        {
            var minutos = await agenda.AtualizarIntervaloAsync(request.Minutos, ct);
            return minutos is null ? NotFound() : Ok(new IntervaloAgendaResponse(minutos.Value));
        }
        catch (ArgumentOutOfRangeException ex)
        {
            return Problem(statusCode: 400, detail: ex.Message);
        }
    }

    private async Task<bool> TemPermissaoAsync(string permissao, CancellationToken ct) =>
        contexto.UsuarioId is Guid usuarioId && contexto.TenantId is Guid tenantId &&
        await autorizacao.TemPermissaoAsync(usuarioId, tenantId, permissao, ct);

    private static AgendamentoClienteResponse Mapear(Agendamento x) => new(x.Id, x.Inicio, x.Fim, x.Status,
        x.Servico?.Nome, x.Unidade?.Nome, x.Profissional?.Nome);
}

public sealed class CriarAgendamentoClienteRequest
{
    [Required] public Guid UnidadeId { get; init; }
    [Required] public Guid ServicoId { get; init; }
    [Required] public Guid ProfissionalId { get; init; }
    [Required] public DateTimeOffset Inicio { get; init; }
}

public sealed class HorariosClienteRequest
{
    [Required] public Guid UnidadeId { get; init; }
    [Required] public Guid ServicoId { get; init; }
    [Required] public Guid ProfissionalId { get; init; }
    [Required] public DateOnly Data { get; init; }
}

public sealed class AtualizarIntervaloAgendaRequest
{
    [Range(5, 60)] public int Minutos { get; init; }
}

public sealed record ServicoClienteResponse(Guid Id, string Nome, string? Descricao, int DuracaoMinutos, decimal Preco);
public sealed record UnidadeClienteResponse(Guid Id, string Nome, string FusoHorario);
public sealed record ProfissionalClienteResponse(Guid Id, string Nome);
public sealed record IntervaloAgendaResponse(int Minutos);
public sealed record AgendamentoClienteResponse(Guid Id, DateTimeOffset Inicio, DateTimeOffset Fim, StatusAgendamento Status, string? Servico, string? Unidade, string? Profissional);
