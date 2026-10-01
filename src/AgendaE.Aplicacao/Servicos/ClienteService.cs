using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Servicos;

public sealed class ClienteService(IClienteRepository clientes, ITenantContext tenantContext) : IClienteService
{
    public Task<IReadOnlyList<Cliente>> ListarAsync(CancellationToken cancellationToken = default) =>
        clientes.ListarAsync(cancellationToken);

    public Task<Cliente?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        clientes.ObterPorIdAsync(id, cancellationToken);

    public async Task<Cliente> CriarAsync(string nome, string? email, string? telefone, string? documento, CancellationToken cancellationToken = default)
    {
        var tenantId = tenantContext.TenantId ?? throw new InvalidOperationException("Tenant autenticado obrigatório.");
        var cliente = new Cliente(tenantId, nome, email, telefone, documento);
        await clientes.AdicionarAsync(cliente, cancellationToken);
        return cliente;
    }

    public async Task<Cliente?> AtualizarAsync(Guid id, string nome, string? email, string? telefone, string? documento, CancellationToken cancellationToken = default)
    {
        var cliente = await clientes.ObterPorIdAsync(id, cancellationToken);
        if (cliente is null)
            return null;

        cliente.AtualizarDados(nome, email, telefone, documento);
        await clientes.SalvarAlteracoesAsync(cancellationToken);
        return cliente;
    }

    public async Task<Cliente?> AlterarStatusAsync(Guid id, bool ativo, CancellationToken cancellationToken = default)
    {
        var cliente = await clientes.ObterPorIdAsync(id, cancellationToken);
        if (cliente is null)
            return null;

        cliente.AlterarStatus(ativo);
        await clientes.SalvarAlteracoesAsync(cancellationToken);
        return cliente;
    }
}
