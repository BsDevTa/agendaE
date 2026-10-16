using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Servicos;

public sealed class AgendaClienteService(
    ITenantContext contexto,
    IClienteRepository clientes,
    IServicoRepository servicos,
    IUnidadeRepository unidades,
    IProfissionalRepository profissionais,
    IProfissionalUnidadeRepository vinculos,
    IDisponibilidadeProfissionalRepository disponibilidades,
    IDisponibilidadeAgenda verificacao,
    IAgendamentoRepository agendamentos,
    IAgendamentoService reserva,
    ITenantConfiguracaoRepository configuracao) : IAgendaClienteService
{
    public async Task<IReadOnlyList<Servico>?> ListarServicosAsync(CancellationToken cancellationToken = default)
    {
        if (await ClienteAtualAsync(cancellationToken) is null) return null;
        return (await servicos.ListarAsync(cancellationToken)).Where(x => x.Ativo).OrderBy(x => x.Nome).ToArray();
    }

    public async Task<IReadOnlyList<Unidade>?> ListarUnidadesAsync(CancellationToken cancellationToken = default)
    {
        if (await ClienteAtualAsync(cancellationToken) is null) return null;
        return (await unidades.ListarAsync(cancellationToken)).Where(x => x.Ativo).OrderBy(x => x.Nome).ToArray();
    }

    public async Task<IReadOnlyList<Profissional>?> ListarProfissionaisAsync(Guid unidadeId, CancellationToken cancellationToken = default)
    {
        if (await ClienteAtualAsync(cancellationToken) is null) return null;
        var unidade = await unidades.ObterPorIdAsync(unidadeId, cancellationToken);
        if (unidade is null || !unidade.Ativo) return null;
        var relacionamentos = await vinculos.ListarAtivosPorUnidadeAsync(unidadeId, cancellationToken);
        var resultado = new List<Profissional>();
        foreach (var relacionamento in relacionamentos)
        {
            var profissional = await profissionais.ObterPorIdAsync(relacionamento.ProfissionalId, cancellationToken);
            if (profissional is { Ativo: true }) resultado.Add(profissional);
        }
        return resultado.OrderBy(x => x.Nome).ToArray();
    }

    public async Task<IReadOnlyList<Agendamento>?> ListarAgendamentosAsync(CancellationToken cancellationToken = default)
    {
        var cliente = await ClienteAtualAsync(cancellationToken);
        return cliente is null ? null : await agendamentos.ListarPorClienteAsync(cliente.Id, cancellationToken);
    }

    public async Task<IReadOnlyList<HorarioClienteDisponivel>?> ListarHorariosAsync(Guid unidadeId, Guid servicoId, Guid profissionalId, DateOnly data, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantObrigatorio();
        if (await ClienteAtualAsync(cancellationToken) is null) return null;
        var unidade = await unidades.ObterPorIdAsync(unidadeId, cancellationToken);
        var servico = await servicos.ObterAtivoAsync(tenantId, servicoId, cancellationToken);
        var profissional = await profissionais.ObterPorIdAsync(profissionalId, cancellationToken);
        var vinculo = await vinculos.ObterPorChaveAsync(profissionalId, unidadeId, cancellationToken);
        if (unidade is null || !unidade.Ativo || servico is null || profissional is null || !profissional.Ativo ||
            profissional.TenantId != tenantId || vinculo is null || !vinculo.Ativo)
            return null;

        TimeZoneInfo fuso;
        try { fuso = TimeZoneInfo.FindSystemTimeZoneById(unidade.FusoHorario); }
        catch (TimeZoneNotFoundException) { return []; }
        catch (InvalidTimeZoneException) { return []; }

        var intervalo = (await configuracao.ObterAsync(tenantId, cancellationToken))?.IntervaloAgendamentoMinutos ?? 15;
        if (!Tenant.IntervaloAgendamentoValido(intervalo))
            throw new InvalidOperationException("A configuração do intervalo de agenda é inválida.");
        if (data < DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, fuso).DateTime)) return [];
        var janelas = await disponibilidades.ListarPorProfissionalAsync(profissionalId, cancellationToken);
        var resultado = new List<HorarioClienteDisponivel>();
        foreach (var janela in janelas.Where(x => x.Ativo && x.UnidadeId == unidadeId && x.DiaSemana == data.DayOfWeek))
        {
            for (var ticks = janela.Inicio.Ticks; ticks + TimeSpan.FromMinutes(servico.DuracaoMinutos).Ticks <= janela.Fim.Ticks; ticks += TimeSpan.FromMinutes(intervalo).Ticks)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var hora = TimeOnly.FromTimeSpan(TimeSpan.FromTicks(ticks));
                var fimLocal = hora.AddMinutes(servico.DuracaoMinutos);
                if (fimLocal <= hora) break;
                var localInicio = data.ToDateTime(hora, DateTimeKind.Unspecified);
                var localFim = data.ToDateTime(fimLocal, DateTimeKind.Unspecified);
                if (fuso.IsInvalidTime(localInicio) || fuso.IsInvalidTime(localFim) ||
                    fuso.IsAmbiguousTime(localInicio) || fuso.IsAmbiguousTime(localFim)) continue;
                var inicio = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(localInicio, fuso), TimeSpan.Zero);
                var fim = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(localFim, fuso), TimeSpan.Zero);
                if (inicio <= DateTimeOffset.UtcNow) continue;
                var livre = await verificacao.VerificarAsync(tenantId, unidadeId, profissionalId, inicio, fim, cancellationToken);
                if (livre.Disponivel) resultado.Add(new HorarioClienteDisponivel(profissionalId, inicio, fim));
            }
        }
        return resultado.OrderBy(x => x.Inicio).ToArray();
    }

    public async Task<Agendamento?> CriarAsync(Guid unidadeId, Guid servicoId, Guid profissionalId, DateTimeOffset inicio, CancellationToken cancellationToken = default)
    {
        var cliente = await ClienteAtualAsync(cancellationToken);
        if (cliente is null) return null;
        if (inicio <= DateTimeOffset.UtcNow) throw new InvalidOperationException("O horário precisa ser futuro.");
        var unidade = await unidades.ObterPorIdAsync(unidadeId, cancellationToken);
        if (unidade is null || !unidade.Ativo) return null;
        TimeZoneInfo fuso;
        try { fuso = TimeZoneInfo.FindSystemTimeZoneById(unidade.FusoHorario); }
        catch (TimeZoneNotFoundException) { return null; }
        catch (InvalidTimeZoneException) { return null; }
        var dataLocal = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(inicio, fuso).DateTime);
        var horarios = await ListarHorariosAsync(unidadeId, servicoId, profissionalId, dataLocal, cancellationToken);
        if (horarios is null || !horarios.Any(x => x.Inicio == inicio))
            throw new InvalidOperationException("O horário selecionado não está disponível para agendamento.");
        return await reserva.CriarAsync(unidadeId, profissionalId, cliente.Id, servicoId, inicio, cancellationToken);
    }

    public async Task<Agendamento?> CancelarAsync(Guid agendamentoId, CancellationToken cancellationToken = default)
    {
        var cliente = await ClienteAtualAsync(cancellationToken);
        if (cliente is null) return null;
        var item = await agendamentos.ObterPorIdEClienteAsync(agendamentoId, cliente.Id, cancellationToken);
        if (item is null) return null;
        item.Cancelar();
        await agendamentos.SalvarAsync(cancellationToken);
        return item;
    }

    public async Task<int?> ObterIntervaloAsync(CancellationToken cancellationToken = default)
    {
        var tenantId = TenantObrigatorio();
        var tenant = await configuracao.ObterAsync(tenantId, cancellationToken);
        return tenant?.IntervaloAgendamentoMinutos;
    }

    public async Task<int?> AtualizarIntervaloAsync(int minutos, CancellationToken cancellationToken = default)
    {
        var tenant = await configuracao.ObterAsync(TenantObrigatorio(), cancellationToken);
        if (tenant is null) return null;
        tenant.AtualizarIntervaloAgendamento(minutos);
        await configuracao.SalvarAsync(cancellationToken);
        return tenant.IntervaloAgendamentoMinutos;
    }

    private async Task<Cliente?> ClienteAtualAsync(CancellationToken cancellationToken)
    {
        if (contexto.UsuarioId is not Guid usuarioId || contexto.TenantId is null) return null;
        var cliente = await clientes.ObterPorUsuarioAsync(usuarioId, cancellationToken);
        return cliente is { Ativo: true } ? cliente : null;
    }

    private Guid TenantObrigatorio() => contexto.TenantId ?? throw new UnauthorizedAccessException("Tenant autenticado obrigatório.");
}
