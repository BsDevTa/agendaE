using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Servicos;

public sealed class DisponibilidadeProfissionalService(
    IDisponibilidadeProfissionalRepository disponibilidades,
    IBloqueioAgendaRepository bloqueios,
    IIndisponibilidadeProfissionalRepository indisponibilidades,
    IProfissionalRepository profissionais,
    IProfissionalUnidadeRepository vinculos,
    IUnidadeRepository unidades,
    ITenantContext tenantContext) : IDisponibilidadeProfissionalService
{
    public async Task<IReadOnlyList<DisponibilidadeProfissional>?> ListarAsync(Guid profissionalId, CancellationToken cancellationToken = default)
    {
        if (!await ProfissionalDoTenantAsync(profissionalId, cancellationToken))
            return null;

        return await disponibilidades.ListarPorProfissionalAsync(profissionalId, cancellationToken);
    }

    public async Task<IReadOnlyList<DisponibilidadeProfissional>?> SubstituirAsync(Guid profissionalId, IReadOnlyList<DisponibilidadeProfissionalRequestData> request, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantObrigatorio();
        if (!await ProfissionalDoTenantAsync(profissionalId, cancellationToken))
            return null;

        var novos = new List<DisponibilidadeProfissional>(request.Count);
        foreach (var item in request)
        {
            var unidade = await unidades.ObterPorIdAsync(item.UnidadeId, cancellationToken);
            if (unidade is null || unidade.TenantId != tenantId)
                return null;

            if (!FusoHorarioValido(unidade.FusoHorario))
                throw new ArgumentException("O fuso horário da unidade é inválido.");

            var vinculo = await vinculos.ObterPorChaveAsync(profissionalId, item.UnidadeId, cancellationToken);
            if (vinculo is null || vinculo.TenantId != tenantId || !vinculo.Ativo)
                throw new InvalidOperationException("O profissional precisa possuir vínculo ativo com a unidade.");

            novos.Add(new DisponibilidadeProfissional(tenantId, profissionalId, item.UnidadeId, item.DiaSemana, item.Inicio, item.Fim));
        }

        ValidarSobreposicoes(novos);
        await disponibilidades.SubstituirPorProfissionalAsync(profissionalId, novos, cancellationToken);
        return novos;
    }

    public async Task<IReadOnlyList<BloqueioAgenda>?> ListarBloqueiosAsync(Guid unidadeId, CancellationToken cancellationToken = default)
    {
        if (!await UnidadeDoTenantAsync(unidadeId, cancellationToken))
            return null;

        return await bloqueios.ListarPorUnidadeAsync(unidadeId, cancellationToken);
    }

    public async Task<BloqueioAgenda?> CriarBloqueioAsync(Guid unidadeId, DateTimeOffset inicio, DateTimeOffset fim, Guid? profissionalId, string? descricao, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantObrigatorio();
        if (!await UnidadeDoTenantAsync(unidadeId, cancellationToken))
            return null;

        if (profissionalId is Guid id && !await ProfissionalDoTenantAsync(id, cancellationToken))
            return null;

        var bloqueio = new BloqueioAgenda(tenantId, unidadeId, inicio, fim, profissionalId, descricao);
        await bloqueios.AdicionarAsync(bloqueio, cancellationToken);
        return bloqueio;
    }

    public async Task<bool> RemoverBloqueioAsync(Guid unidadeId, Guid id, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantObrigatorio();
        var bloqueio = await bloqueios.ObterPorIdAsync(id, cancellationToken);
        if (bloqueio is null || bloqueio.TenantId != tenantId || bloqueio.UnidadeId != unidadeId)
            return false;

        await bloqueios.RemoverAsync(bloqueio, cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<IndisponibilidadeProfissional>?> ListarIndisponibilidadesAsync(Guid profissionalId, CancellationToken cancellationToken = default)
    {
        if (!await ProfissionalDoTenantAsync(profissionalId, cancellationToken))
            return null;

        return await indisponibilidades.ListarPorProfissionalAsync(profissionalId, cancellationToken);
    }

    public async Task<IndisponibilidadeProfissional?> CriarIndisponibilidadeAsync(Guid profissionalId, DateTimeOffset inicio, DateTimeOffset fim, TipoIndisponibilidadeProfissional tipo, string? descricao, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantObrigatorio();
        if (!await ProfissionalDoTenantAsync(profissionalId, cancellationToken))
            return null;

        var indisponibilidade = new IndisponibilidadeProfissional(tenantId, profissionalId, inicio, fim, tipo, descricao);
        await indisponibilidades.AdicionarAsync(indisponibilidade, cancellationToken);
        return indisponibilidade;
    }

    public async Task<bool> RemoverIndisponibilidadeAsync(Guid profissionalId, Guid id, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantObrigatorio();
        var indisponibilidade = await indisponibilidades.ObterPorIdAsync(id, cancellationToken);
        if (indisponibilidade is null || indisponibilidade.TenantId != tenantId || indisponibilidade.ProfissionalId != profissionalId)
            return false;

        await indisponibilidades.RemoverAsync(indisponibilidade, cancellationToken);
        return true;
    }

    private async Task<bool> ProfissionalDoTenantAsync(Guid profissionalId, CancellationToken cancellationToken)
    {
        var tenantId = TenantObrigatorio();
        var profissional = await profissionais.ObterPorIdAsync(profissionalId, cancellationToken);
        return profissional is not null && profissional.TenantId == tenantId;
    }

    private async Task<bool> UnidadeDoTenantAsync(Guid unidadeId, CancellationToken cancellationToken)
    {
        var tenantId = TenantObrigatorio();
        var unidade = await unidades.ObterPorIdAsync(unidadeId, cancellationToken);
        return unidade is not null && unidade.TenantId == tenantId;
    }

    private Guid TenantObrigatorio() =>
        tenantContext.TenantId ?? throw new InvalidOperationException("Tenant autenticado obrigatório.");

    private static bool FusoHorarioValido(string fusoHorario)
    {
        try
        {
            _ = TimeZoneInfo.FindSystemTimeZoneById(fusoHorario);
            return true;
        }
        catch (TimeZoneNotFoundException)
        {
            return false;
        }
        catch (InvalidTimeZoneException)
        {
            return false;
        }
    }

    private static void ValidarSobreposicoes(IReadOnlyList<DisponibilidadeProfissional> disponibilidades)
    {
        foreach (var grupo in disponibilidades.GroupBy(x => new { x.UnidadeId, x.DiaSemana }))
        {
            var ordenadas = grupo.OrderBy(x => x.Inicio).ToList();
            for (var i = 1; i < ordenadas.Count; i++)
            {
                if (ordenadas[i].Inicio < ordenadas[i - 1].Fim)
                    throw new ArgumentException("Há sobreposição de disponibilidades para a unidade e dia informados.");
            }
        }
    }
}
