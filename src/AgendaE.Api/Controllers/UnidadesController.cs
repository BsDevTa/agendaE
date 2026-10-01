using System.ComponentModel.DataAnnotations;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using AgendaE.Infraestrutura.Seguranca;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaE.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/unidades")]
public sealed class UnidadesController(
    IUnidadeService unidades,
    IAutorizacaoPermissao autorizacao,
    ITenantContext tenantContext) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<UnidadeResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.UnidadesVisualizar, cancellationToken))
            return Forbid();

        var resultado = await unidades.ListarAsync(cancellationToken);
        return Ok(resultado.Select(Mapear));
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(UnidadeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ObterPorId(Guid id, CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.UnidadesVisualizar, cancellationToken))
            return Forbid();

        var unidade = await unidades.ObterPorIdAsync(id, cancellationToken);
        return unidade is null ? NotFound() : Ok(Mapear(unidade));
    }

    [HttpPost]
    [ProducesResponseType(typeof(UnidadeResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Criar([FromBody] UnidadeRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        if (!await TemPermissaoAsync(Permissoes.UnidadesCriar, cancellationToken))
            return Forbid();

        var unidade = await unidades.CriarAsync(request.EstabelecimentoId, request.Nome, request.FusoHorario, cancellationToken);
        return CreatedAtAction(nameof(ObterPorId), new { id = unidade.Id }, Mapear(unidade));
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(UnidadeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Atualizar(Guid id, [FromBody] UnidadeRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        if (!await TemPermissaoAsync(Permissoes.UnidadesAlterar, cancellationToken))
            return Forbid();

        var unidade = await unidades.AtualizarAsync(id, request.EstabelecimentoId, request.Nome, request.FusoHorario, cancellationToken);
        return unidade is null ? NotFound() : Ok(Mapear(unidade));
    }

    [HttpPatch("{id}/status")]
    [ProducesResponseType(typeof(UnidadeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AlterarStatus(Guid id, [FromBody] UnidadeStatusRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        if (!await TemPermissaoAsync(Permissoes.UnidadesAlterar, cancellationToken))
            return Forbid();

        var unidade = await unidades.AlterarStatusAsync(id, request.Ativo!.Value, cancellationToken);
        return unidade is null ? NotFound() : Ok(Mapear(unidade));
    }

    [HttpGet("{id}/horarios")]
    [ProducesResponseType(typeof(IReadOnlyList<HorarioFuncionamentoUnidadeResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListarHorarios(Guid id, CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.UnidadesVisualizar, cancellationToken))
            return Forbid();

        var unidade = await unidades.ObterPorIdAsync(id, cancellationToken);
        if (unidade is null)
            return NotFound();

        var horarios = await unidades.ListarHorariosAsync(id, cancellationToken);
        return Ok(horarios.Select(Mapear));
    }

    [HttpPut("{id}/horarios")]
    [ProducesResponseType(typeof(IReadOnlyList<HorarioFuncionamentoUnidadeResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AtualizarHorarios(Guid id, [FromBody] IReadOnlyList<HorarioFuncionamentoUnidadeRequest> request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        if (!await TemPermissaoAsync(Permissoes.UnidadesAlterar, cancellationToken))
            return Forbid();

        try
        {
            var horarios = await unidades.AtualizarHorariosAsync(id, request.Select(x => new HorarioFuncionamentoUnidadeRequestData(x.DiaSemana, x.Inicio, x.Fim)).ToList(), cancellationToken);
            return Ok(horarios.Select(Mapear));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpGet("{id}/excecoes")]
    [ProducesResponseType(typeof(IReadOnlyList<ExcecaoHorarioUnidadeResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListarExcecoes(Guid id, CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.UnidadesVisualizar, cancellationToken))
            return Forbid();

        var unidade = await unidades.ObterPorIdAsync(id, cancellationToken);
        if (unidade is null)
            return NotFound();

        var excecoes = await unidades.ListarExcecoesAsync(id, cancellationToken);
        return Ok(excecoes.Select(Mapear));
    }

    [HttpPost("{id}/excecoes")]
    [ProducesResponseType(typeof(ExcecaoHorarioUnidadeResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CriarExcecao(Guid id, [FromBody] ExcecaoHorarioUnidadeRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        if (!await TemPermissaoAsync(Permissoes.UnidadesAlterar, cancellationToken))
            return Forbid();

        try
        {
            var excecao = await unidades.CriarExcecaoAsync(id, request.Data, request.Inicio, request.Fim, request.Fechada, request.Descricao, cancellationToken);
            return CreatedAtAction(nameof(ListarExcecoes), new { id }, Mapear(excecao));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (ArgumentException)
        {
            return ValidationProblem();
        }
    }

    [HttpPut("{id}/excecoes/{excecaoId}")]
    [ProducesResponseType(typeof(ExcecaoHorarioUnidadeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AtualizarExcecao(Guid id, Guid excecaoId, [FromBody] ExcecaoHorarioUnidadeRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ValidationProblemDetails(ModelState));

        if (!await TemPermissaoAsync(Permissoes.UnidadesAlterar, cancellationToken))
            return Forbid();

        var excecao = await unidades.AtualizarExcecaoAsync(id, excecaoId, request.Data, request.Inicio, request.Fim, request.Fechada, request.Descricao, cancellationToken);
        return excecao is null ? NotFound() : Ok(Mapear(excecao));
    }

    [HttpDelete("{id}/excecoes/{excecaoId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RemoverExcecao(Guid id, Guid excecaoId, CancellationToken cancellationToken)
    {
        if (!await TemPermissaoAsync(Permissoes.UnidadesAlterar, cancellationToken))
            return Forbid();

        var removido = await unidades.RemoverExcecaoAsync(id, excecaoId, cancellationToken);
        return removido ? NoContent() : NotFound();
    }

    private async Task<bool> TemPermissaoAsync(string permissao, CancellationToken cancellationToken)
    {
        if (tenantContext.UsuarioId is not Guid usuarioId || tenantContext.TenantId is not Guid tenantId)
            return false;

        return await autorizacao.TemPermissaoAsync(usuarioId, tenantId, permissao, cancellationToken);
    }

    private static UnidadeResponse Mapear(Unidade unidade) => new(
        unidade.Id,
        unidade.TenantId,
        unidade.EstabelecimentoId,
        unidade.Nome,
        unidade.FusoHorario,
        unidade.Ativo,
        unidade.CriadoEm,
        unidade.AtualizadoEm);

    private static HorarioFuncionamentoUnidadeResponse Mapear(HorarioFuncionamentoUnidade horario) => new(
        horario.Id,
        horario.TenantId,
        horario.UnidadeId,
        horario.DiaSemana,
        horario.Inicio,
        horario.Fim,
        horario.Ativo,
        horario.CriadoEm);

    private static ExcecaoHorarioUnidadeResponse Mapear(ExcecaoHorarioUnidade excecao) => new(
        excecao.Id,
        excecao.TenantId,
        excecao.UnidadeId,
        excecao.Data,
        excecao.Inicio,
        excecao.Fim,
        excecao.Fechada,
        excecao.Descricao,
        excecao.Ativo,
        excecao.CriadoEm);
}

public sealed class UnidadeRequest
{
    [Required]
    public Guid EstabelecimentoId { get; init; }

    [Required]
    [StringLength(180)]
    public string Nome { get; init; } = string.Empty;

    [StringLength(80)]
    public string? FusoHorario { get; init; }
}

public sealed class UnidadeStatusRequest
{
    [Required]
    public bool? Ativo { get; init; }
}

public sealed class HorarioFuncionamentoUnidadeRequest
{
    [Required]
    public DayOfWeek DiaSemana { get; init; }

    [Required]
    public TimeOnly Inicio { get; init; }

    [Required]
    public TimeOnly Fim { get; init; }
}

public sealed class ExcecaoHorarioUnidadeRequest
{
    [Required]
    public DateOnly Data { get; init; }

    public TimeOnly? Inicio { get; init; }
    public TimeOnly? Fim { get; init; }
    public bool Fechada { get; init; }
    public string? Descricao { get; init; }
}

public sealed record UnidadeResponse(
    Guid Id,
    Guid TenantId,
    Guid EstabelecimentoId,
    string Nome,
    string FusoHorario,
    bool Ativo,
    DateTimeOffset CriadoEm,
    DateTimeOffset? AtualizadoEm);

public sealed record HorarioFuncionamentoUnidadeResponse(
    Guid Id,
    Guid TenantId,
    Guid UnidadeId,
    DayOfWeek DiaSemana,
    TimeOnly Inicio,
    TimeOnly Fim,
    bool Ativo,
    DateTimeOffset CriadoEm);

public sealed record ExcecaoHorarioUnidadeResponse(
    Guid Id,
    Guid TenantId,
    Guid UnidadeId,
    DateOnly Data,
    TimeOnly? Inicio,
    TimeOnly? Fim,
    bool Fechada,
    string? Descricao,
    bool Ativo,
    DateTimeOffset CriadoEm);
