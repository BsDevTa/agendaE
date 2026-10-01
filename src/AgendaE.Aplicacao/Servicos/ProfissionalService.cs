using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Servicos;

public sealed class ProfissionalService(
    IProfissionalRepository profissionais,
    IProfissionalUnidadeRepository profissionaisUnidades,
    IUnidadeRepository unidades,
    ITenantContext tenantContext) : IProfissionalService
{
    public Task<IReadOnlyList<Profissional>> ListarAsync(CancellationToken cancellationToken = default) =>
        profissionais.ListarAsync(cancellationToken);

    public Task<Profissional?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        profissionais.ObterPorIdAsync(id, cancellationToken);

    public async Task<Profissional> CriarAsync(string nome, Guid? usuarioId, CancellationToken cancellationToken = default)
    {
        var tenantId = tenantContext.TenantId ?? throw new InvalidOperationException("Tenant autenticado obrigatório.");
        var profissional = new Profissional(tenantId, nome, usuarioId);
        await profissionais.AdicionarAsync(profissional, cancellationToken);
        return profissional;
    }

    public async Task<Profissional?> AtualizarAsync(Guid id, string nome, Guid? usuarioId, CancellationToken cancellationToken = default)
    {
        var profissional = await profissionais.ObterPorIdAsync(id, cancellationToken);
        if (profissional is null)
            return null;

        profissional.AtualizarDados(nome, usuarioId);
        await profissionais.SalvarAlteracoesAsync(cancellationToken);
        return profissional;
    }

    public async Task<Profissional?> AlterarStatusAsync(Guid id, bool ativo, CancellationToken cancellationToken = default)
    {
        var profissional = await profissionais.ObterPorIdAsync(id, cancellationToken);
        if (profissional is null)
            return null;

        profissional.AlterarStatus(ativo);
        await profissionais.SalvarAlteracoesAsync(cancellationToken);
        return profissional;
    }

    public Task<IReadOnlyList<ProfissionalUnidade>> ListarUnidadesAsync(Guid profissionalId, CancellationToken cancellationToken = default) =>
        profissionaisUnidades.ListarPorProfissionalAsync(profissionalId, cancellationToken);

    public async Task<ProfissionalUnidade?> VincularUnidadeAsync(Guid profissionalId, Guid unidadeId, CancellationToken cancellationToken = default)
    {
        var tenantId = tenantContext.TenantId ?? throw new InvalidOperationException("Tenant autenticado obrigatório.");

        var profissional = await profissionais.ObterPorIdAsync(profissionalId, cancellationToken);
        if (profissional is null || profissional.TenantId != tenantId)
            return null;

        var unidade = await unidades.ObterPorIdAsync(unidadeId, cancellationToken);
        if (unidade is null || unidade.TenantId != tenantId)
            return null;

        var vinculoExistente = await profissionaisUnidades.ObterPorChaveAsync(profissionalId, unidadeId, cancellationToken);
        if (vinculoExistente is not null)
            return vinculoExistente;

        var vinculo = new ProfissionalUnidade(tenantId, profissionalId, unidadeId);
        await profissionaisUnidades.AdicionarAsync(vinculo, cancellationToken);
        return vinculo;
    }

    public async Task<bool> RemoverVinculoAsync(Guid profissionalId, Guid unidadeId, CancellationToken cancellationToken = default)
    {
        var tenantId = tenantContext.TenantId ?? throw new InvalidOperationException("Tenant autenticado obrigatório.");

        var vinculo = await profissionaisUnidades.ObterPorChaveAsync(profissionalId, unidadeId, cancellationToken);
        if (vinculo is null || vinculo.TenantId != tenantId)
            return false;

        await profissionaisUnidades.RemoverAsync(vinculo, cancellationToken);
        return true;
    }
}
