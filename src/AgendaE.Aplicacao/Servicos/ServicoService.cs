using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Servicos;

public sealed class ServicoService(IServicoRepository servicos, ITenantContext tenantContext) : IServicoService
{
    public Task<IReadOnlyList<Servico>> ListarAsync(CancellationToken cancellationToken = default) =>
        servicos.ListarAsync(cancellationToken);

    public Task<Servico?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        servicos.ObterPorIdAsync(id, cancellationToken);

    public async Task<Servico> CriarAsync(string nome, string? descricao, int duracaoMinutos, decimal preco, CancellationToken cancellationToken = default)
    {
        var tenantId = tenantContext.TenantId ?? throw new InvalidOperationException("Tenant autenticado obrigatório.");
        var servico = new Servico(tenantId, nome, duracaoMinutos, preco, descricao);
        await servicos.AdicionarAsync(servico, cancellationToken);
        return servico;
    }

    public async Task<Servico?> AtualizarAsync(Guid id, string nome, string? descricao, int duracaoMinutos, decimal preco, CancellationToken cancellationToken = default)
    {
        var servico = await servicos.ObterPorIdAsync(id, cancellationToken);
        if (servico is null)
            return null;

        servico.AtualizarDados(nome, duracaoMinutos, preco, descricao);
        await servicos.SalvarAlteracoesAsync(cancellationToken);
        return servico;
    }

    public async Task<Servico?> AlterarStatusAsync(Guid id, bool ativo, CancellationToken cancellationToken = default)
    {
        var servico = await servicos.ObterPorIdAsync(id, cancellationToken);
        if (servico is null)
            return null;

        servico.AlterarStatus(ativo);
        await servicos.SalvarAlteracoesAsync(cancellationToken);
        return servico;
    }
}
