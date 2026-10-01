using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Servicos;

public sealed class AgendamentoService(
    IAgendamentoRepository agendamentos,
    ReservaAgendamentoService reserva,
    IUnidadeRepository unidades,
    IProfissionalRepository profissionais,
    IClienteRepository clientes,
    IServicoRepository servicos,
    ITenantContext tenantContext) : IAgendamentoService
{
    public Task<IReadOnlyList<Agendamento>> ListarAsync(CancellationToken cancellationToken = default) =>
        agendamentos.ListarAsync(cancellationToken);

    public Task<Agendamento?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        agendamentos.ObterPorIdAsync(id, cancellationToken);

    public async Task<Agendamento?> CriarAsync(Guid unidadeId, Guid profissionalId, Guid clienteId, Guid servicoId, DateTimeOffset inicio, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantObrigatorio();
        if (!await ExisteNoTenantAsync(unidades, unidadeId, tenantId, cancellationToken) ||
            !await ExisteNoTenantAsync(profissionais, profissionalId, tenantId, cancellationToken) ||
            !await ExisteNoTenantAsync(clientes, clienteId, tenantId, cancellationToken) ||
            !await ExisteNoTenantAsync(servicos, servicoId, tenantId, cancellationToken))
            return null;

        var id = await reserva.ReservarAsync(unidadeId, profissionalId, clienteId, servicoId, inicio, cancellationToken);
        return await agendamentos.ObterPorIdAsync(id, cancellationToken);
    }

    public async Task<Agendamento?> CancelarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var agendamento = await agendamentos.ObterPorIdAsync(id, cancellationToken);
        if (agendamento is null || agendamento.TenantId != TenantObrigatorio())
            return null;

        agendamento.Cancelar();
        await agendamentos.SalvarAsync(cancellationToken);
        return agendamento;
    }

    public async Task<Agendamento?> ConcluirAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var agendamento = await agendamentos.ObterPorIdAsync(id, cancellationToken);
        if (agendamento is null || agendamento.TenantId != TenantObrigatorio())
            return null;

        agendamento.Concluir();
        await agendamentos.SalvarAsync(cancellationToken);
        return agendamento;
    }

    private Guid TenantObrigatorio() =>
        tenantContext.TenantId ?? throw new UnauthorizedAccessException("Tenant autenticado obrigatório.");

    private static async Task<bool> ExisteNoTenantAsync<TEntity>(
        TEntity repository,
        Guid id,
        Guid tenantId,
        CancellationToken cancellationToken)
        where TEntity : class
    {
        return repository switch
        {
            IUnidadeRepository unidades => (await unidades.ObterPorIdAsync(id, cancellationToken))?.TenantId == tenantId,
            IProfissionalRepository profissionais => (await profissionais.ObterPorIdAsync(id, cancellationToken))?.TenantId == tenantId,
            IClienteRepository clientes => (await clientes.ObterPorIdAsync(id, cancellationToken))?.TenantId == tenantId,
            IServicoRepository servicos => (await servicos.ObterPorIdAsync(id, cancellationToken))?.TenantId == tenantId,
            _ => false
        };
    }
}
