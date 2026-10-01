using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Servicos;

public sealed class UnidadeService(
    IUnidadeRepository unidades,
    IHorarioFuncionamentoUnidadeRepository horarios,
    IExcecaoHorarioUnidadeRepository excecoes,
    ITenantContext tenantContext) : IUnidadeService
{
    public Task<IReadOnlyList<Unidade>> ListarAsync(CancellationToken cancellationToken = default) =>
        unidades.ListarAsync(cancellationToken);

    public Task<Unidade?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        unidades.ObterPorIdAsync(id, cancellationToken);

    public async Task<Unidade> CriarAsync(Guid estabelecimentoId, string nome, string? fusoHorario, CancellationToken cancellationToken = default)
    {
        var tenantId = tenantContext.TenantId ?? throw new InvalidOperationException("Tenant autenticado obrigatório.");
        var unidade = new Unidade(tenantId, estabelecimentoId, nome, fusoHorario ?? "America/Bahia");
        await unidades.AdicionarAsync(unidade, cancellationToken);
        return unidade;
    }

    public async Task<Unidade?> AtualizarAsync(Guid id, Guid estabelecimentoId, string nome, string? fusoHorario, CancellationToken cancellationToken = default)
    {
        var unidade = await unidades.ObterPorIdAsync(id, cancellationToken);
        if (unidade is null)
            return null;

        unidade.AtualizarDados(estabelecimentoId, nome, fusoHorario ?? "America/Bahia");
        await unidades.SalvarAlteracoesAsync(cancellationToken);
        return unidade;
    }

    public async Task<Unidade?> AlterarStatusAsync(Guid id, bool ativo, CancellationToken cancellationToken = default)
    {
        var unidade = await unidades.ObterPorIdAsync(id, cancellationToken);
        if (unidade is null)
            return null;

        unidade.AlterarStatus(ativo);
        await unidades.SalvarAlteracoesAsync(cancellationToken);
        return unidade;
    }

    public Task<IReadOnlyList<HorarioFuncionamentoUnidade>> ListarHorariosAsync(Guid unidadeId, CancellationToken cancellationToken = default) =>
        horarios.ListarPorUnidadeAsync(unidadeId, cancellationToken);

    public async Task<IReadOnlyList<HorarioFuncionamentoUnidade>> AtualizarHorariosAsync(Guid unidadeId, IReadOnlyList<HorarioFuncionamentoUnidadeRequestData> horariosRequest, CancellationToken cancellationToken = default)
    {
        var tenantId = tenantContext.TenantId ?? throw new InvalidOperationException("Tenant autenticado obrigatório.");
        var unidade = await unidades.ObterPorIdAsync(unidadeId, cancellationToken);
        if (unidade is null || unidade.TenantId != tenantId)
            throw new KeyNotFoundException("Unidade não encontrada no tenant autenticado.");

        var horariosNovos = horariosRequest
            .Select(x => new HorarioFuncionamentoUnidade(tenantId, unidadeId, x.DiaSemana, x.Inicio, x.Fim))
            .ToList();

        ValidarHorariosNaoSobrepostos(horariosNovos);

        var atuais = await horarios.ListarPorUnidadeAsync(unidadeId, cancellationToken);
        foreach (var atual in atuais)
            await horarios.RemoverAsync(atual, cancellationToken);

        foreach (var novo in horariosNovos)
            await horarios.AdicionarAsync(novo, cancellationToken);

        return horariosNovos;
    }

    public Task<IReadOnlyList<ExcecaoHorarioUnidade>> ListarExcecoesAsync(Guid unidadeId, CancellationToken cancellationToken = default) =>
        excecoes.ListarPorUnidadeAsync(unidadeId, cancellationToken);

    public async Task<ExcecaoHorarioUnidade> CriarExcecaoAsync(Guid unidadeId, DateOnly data, TimeOnly? inicio, TimeOnly? fim, bool fechada, string? descricao, CancellationToken cancellationToken = default)
    {
        var tenantId = tenantContext.TenantId ?? throw new InvalidOperationException("Tenant autenticado obrigatório.");
        var unidade = await unidades.ObterPorIdAsync(unidadeId, cancellationToken);
        if (unidade is null || unidade.TenantId != tenantId)
            throw new KeyNotFoundException("Unidade não encontrada no tenant autenticado.");

        var excecao = new ExcecaoHorarioUnidade(tenantId, unidadeId, data, inicio, fim, fechada, descricao);
        await ValidarExcecaoNaoSobreposta(unidadeId, excecao, cancellationToken: cancellationToken);
        await excecoes.AdicionarAsync(excecao, cancellationToken);
        return excecao;
    }

    public async Task<ExcecaoHorarioUnidade?> AtualizarExcecaoAsync(Guid unidadeId, Guid excecaoId, DateOnly data, TimeOnly? inicio, TimeOnly? fim, bool fechada, string? descricao, CancellationToken cancellationToken = default)
    {
        var tenantId = tenantContext.TenantId ?? throw new InvalidOperationException("Tenant autenticado obrigatório.");
        var excecao = await excecoes.ObterPorIdAsync(excecaoId, cancellationToken);
        if (excecao is null || excecao.TenantId != tenantId || excecao.UnidadeId != unidadeId)
            return null;

        var novaExcecao = new ExcecaoHorarioUnidade(tenantId, unidadeId, data, inicio, fim, fechada, descricao);
        await ValidarExcecaoNaoSobreposta(unidadeId, novaExcecao, ignorarId: excecaoId, cancellationToken: cancellationToken);
        excecao.AtualizarDados(data, inicio, fim, fechada, descricao);
        await excecoes.SalvarAlteracoesAsync(cancellationToken);
        return excecao;
    }

    public async Task<bool> RemoverExcecaoAsync(Guid unidadeId, Guid excecaoId, CancellationToken cancellationToken = default)
    {
        var tenantId = tenantContext.TenantId ?? throw new InvalidOperationException("Tenant autenticado obrigatório.");
        var excecao = await excecoes.ObterPorIdAsync(excecaoId, cancellationToken);
        if (excecao is null || excecao.TenantId != tenantId || excecao.UnidadeId != unidadeId)
            return false;

        await excecoes.RemoverAsync(excecao, cancellationToken);
        return true;
    }

    private static void ValidarHorariosNaoSobrepostos(IReadOnlyList<HorarioFuncionamentoUnidade> horarios)
    {
        foreach (var grupo in horarios.GroupBy(x => x.DiaSemana))
        {
            var ordenado = grupo.OrderBy(x => x.Inicio).ToList();
            for (var i = 1; i < ordenado.Count; i++)
            {
                var anterior = ordenado[i - 1];
                var atual = ordenado[i];
                if (atual.Inicio < anterior.Fim)
                    throw new ArgumentException("Há sobreposição de horários no mesmo dia para a unidade.");
            }
        }
    }

    private async Task ValidarExcecaoNaoSobreposta(Guid unidadeId, ExcecaoHorarioUnidade excecao, Guid? ignorarId = null, CancellationToken cancellationToken = default)
    {
        var existentes = await excecoes.ListarPorUnidadeAsync(unidadeId, cancellationToken);
        foreach (var existente in existentes.Where(x => x.Id != ignorarId && x.Ativo))
        {
            if (existente.Data != excecao.Data)
                continue;

            if (existente.Fechada || excecao.Fechada)
                throw new ArgumentException("Exceção fechada não pode coexistir com outra exceção no mesmo dia.");

            if (excecao.Inicio is null || excecao.Fim is null || existente.Inicio is null || existente.Fim is null)
                continue;

            if (excecao.Inicio < existente.Fim && excecao.Fim > existente.Inicio)
                throw new ArgumentException("A exceção informada sobrepõe outra exceção no mesmo dia.");
        }
    }
}
