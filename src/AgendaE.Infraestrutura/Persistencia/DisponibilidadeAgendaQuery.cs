using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class DisponibilidadeAgendaQuery(AgendaEDbContext dbContext) : IDisponibilidadeAgenda
{
    public async Task<ResultadoDisponibilidade> VerificarAsync(
        Guid tenantId,
        Guid unidadeId,
        Guid profissionalId,
        DateTimeOffset inicio,
        DateTimeOffset fim,
        CancellationToken cancellationToken = default)
    {
        if (tenantId == Guid.Empty || unidadeId == Guid.Empty || profissionalId == Guid.Empty || fim <= inicio)
            return Negada(MotivoIndisponibilidadeAgenda.ParametrosInvalidos);

        var unidade = await dbContext.Unidades.AsNoTracking()
            .SingleOrDefaultAsync(x => x.TenantId == tenantId && x.Id == unidadeId && x.Ativo, cancellationToken);
        if (unidade is null) return Negada(MotivoIndisponibilidadeAgenda.UnidadeInexistenteOuInativa);

        var profissional = await dbContext.Profissionais.AsNoTracking()
            .SingleOrDefaultAsync(x => x.TenantId == tenantId && x.Id == profissionalId && x.Ativo, cancellationToken);
        if (profissional is null) return Negada(MotivoIndisponibilidadeAgenda.ProfissionalInexistenteOuInativo);
        var associadoAUnidade = await dbContext.ProfissionaisUnidades.AsNoTracking().AnyAsync(x =>
            x.TenantId == tenantId && x.ProfissionalId == profissionalId && x.UnidadeId == unidadeId && x.Ativo,
            cancellationToken);
        if (!associadoAUnidade)
            return Negada(MotivoIndisponibilidadeAgenda.ProfissionalIndisponivel);

        TimeZoneInfo fuso;
        try
        {
            fuso = TimeZoneInfo.FindSystemTimeZoneById(unidade.FusoHorario);
        }
        catch (TimeZoneNotFoundException)
        {
            return Negada(MotivoIndisponibilidadeAgenda.FusoHorarioDaUnidadeInvalido);
        }
        catch (InvalidTimeZoneException)
        {
            return Negada(MotivoIndisponibilidadeAgenda.FusoHorarioDaUnidadeInvalido);
        }

        var inicioLocal = TimeZoneInfo.ConvertTime(inicio, fuso);
        var fimLocal = TimeZoneInfo.ConvertTime(fim, fuso);
        var dataLocal = DateOnly.FromDateTime(inicioLocal.DateTime);
        if (DateOnly.FromDateTime(fimLocal.DateTime) != dataLocal ||
            !await UnidadeAbertaAsync(tenantId, unidadeId, dataLocal, inicioLocal, fimLocal, cancellationToken))
            return Negada(MotivoIndisponibilidadeAgenda.ForaDoHorarioDaUnidade);

        var diaSemana = inicioLocal.DayOfWeek;
        var horarioProfissional = await dbContext.DisponibilidadesProfissionais.AsNoTracking().AnyAsync(x =>
            x.TenantId == tenantId && x.UnidadeId == unidadeId && x.ProfissionalId == profissionalId && x.Ativo &&
            x.DiaSemana == diaSemana && x.Inicio <= TimeOnly.FromDateTime(inicioLocal.DateTime) &&
            x.Fim >= TimeOnly.FromDateTime(fimLocal.DateTime), cancellationToken);
        if (!horarioProfissional) return Negada(MotivoIndisponibilidadeAgenda.ProfissionalIndisponivel);

        var bloqueado = await dbContext.BloqueiosAgenda.AsNoTracking().AnyAsync(x =>
            x.TenantId == tenantId && x.UnidadeId == unidadeId && x.Ativo &&
            (!x.ProfissionalId.HasValue || x.ProfissionalId == profissionalId) &&
            x.Inicio < fim && x.Fim > inicio, cancellationToken);
        if (bloqueado) return Negada(MotivoIndisponibilidadeAgenda.Bloqueio);

        var indisponibilidade = await dbContext.IndisponibilidadesProfissionais.AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.ProfissionalId == profissionalId && x.Ativo && x.Inicio < fim && x.Fim > inicio)
            .FirstOrDefaultAsync(cancellationToken);
        if (indisponibilidade is not null)
            return Negada(MotivoIndisponibilidadeAgenda.IndisponibilidadeProfissional, indisponibilidade.Tipo);

        var conflito = await dbContext.Agendamentos.AsNoTracking().AnyAsync(x =>
            x.TenantId == tenantId && x.UnidadeId == unidadeId && x.ProfissionalId == profissionalId &&
            x.Status != StatusAgendamento.Cancelado && x.Inicio < fim && x.Fim > inicio, cancellationToken);
        return conflito
            ? Negada(MotivoIndisponibilidadeAgenda.Conflito)
            : new ResultadoDisponibilidade(true);
    }

    private async Task<bool> UnidadeAbertaAsync(
        Guid tenantId,
        Guid unidadeId,
        DateOnly data,
        DateTimeOffset inicioLocal,
        DateTimeOffset fimLocal,
        CancellationToken cancellationToken)
    {
        var excecoes = await dbContext.ExcecoesHorarioUnidade.AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UnidadeId == unidadeId && x.Data == data && x.Ativo)
            .ToListAsync(cancellationToken);
        if (excecoes.Count > 0)
        {
            if (excecoes.Any(x => x.Fechada)) return false;
            var inicio = TimeOnly.FromDateTime(inicioLocal.DateTime);
            var fim = TimeOnly.FromDateTime(fimLocal.DateTime);
            return excecoes.Any(x => x.Inicio <= inicio && x.Fim >= fim);
        }

        var diaSemana = inicioLocal.DayOfWeek;
        var horario = await dbContext.HorariosFuncionamentoUnidade.AsNoTracking().AnyAsync(x =>
            x.TenantId == tenantId && x.UnidadeId == unidadeId && x.DiaSemana == diaSemana && x.Ativo &&
            x.Inicio <= TimeOnly.FromDateTime(inicioLocal.DateTime) && x.Fim >= TimeOnly.FromDateTime(fimLocal.DateTime), cancellationToken);
        return horario;
    }

    private static ResultadoDisponibilidade Negada(
        MotivoIndisponibilidadeAgenda motivo,
        TipoIndisponibilidadeProfissional? tipo = null) => new(false, motivo, tipo);
}
