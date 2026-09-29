using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Servicos;

public sealed class ReservaAgendamentoService(ITenantContext tenantContext, IAgendamentoRepository repository)
{
    public async Task<Guid> ReservarAsync(Guid unidadeId, Guid profissionalId, Guid clienteId,
        DateTimeOffset inicio, DateTimeOffset fim, CancellationToken cancellationToken = default)
    {
        var tenantId = tenantContext.TenantId ?? throw new UnauthorizedAccessException("Tenant autenticado obrigatório.");
        if (fim <= inicio) throw new ArgumentException("O término deve ocorrer após o início.");

        if (await repository.ExisteConflitoAsync(tenantId, unidadeId, profissionalId, inicio, fim, cancellationToken))
            throw new HorarioIndisponivelException();

        var agendamento = new Agendamento(tenantId, unidadeId, profissionalId, clienteId, inicio, fim);
        await repository.AdicionarAsync(agendamento, cancellationToken);
        await repository.SalvarAsync(cancellationToken);
        return agendamento.Id;
    }
}

public sealed class HorarioIndisponivelException() : Exception("O profissional já possui um agendamento nesse intervalo.");
