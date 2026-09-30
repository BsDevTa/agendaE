using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Servicos;

public sealed class ReservaAgendamentoService(
    ITenantContext tenantContext,
    IServicoRepository servicos,
    IDisponibilidadeAgenda disponibilidade,
    IAgendamentoRepository repository)
{
    public async Task<Guid> ReservarAsync(Guid unidadeId, Guid profissionalId, Guid clienteId, Guid servicoId,
        DateTimeOffset inicio, CancellationToken cancellationToken = default)
    {
        var tenantId = tenantContext.TenantId ?? throw new UnauthorizedAccessException("Tenant autenticado obrigatório.");
        var servico = await servicos.ObterAtivoAsync(tenantId, servicoId, cancellationToken)
            ?? throw new InvalidOperationException("Serviço inexistente ou inativo para o tenant atual.");
        var fim = inicio.AddMinutes(servico.DuracaoMinutos);

        var resultado = await disponibilidade.VerificarAsync(tenantId, unidadeId, profissionalId, inicio, fim, cancellationToken);
        if (!resultado.Disponivel && resultado.Motivo == MotivoIndisponibilidadeAgenda.Conflito)
            throw new HorarioIndisponivelException();
        if (!resultado.Disponivel)
            throw new InvalidOperationException($"O intervalo não está disponível: {resultado.Motivo}.");

        var agendamento = new Agendamento(tenantId, unidadeId, profissionalId, clienteId, servicoId, inicio, fim);
        await repository.AdicionarAsync(agendamento, cancellationToken);
        await repository.SalvarAsync(cancellationToken);
        return agendamento.Id;
    }
}

public sealed class HorarioIndisponivelException() : Exception("O profissional já possui um agendamento nesse intervalo.");
