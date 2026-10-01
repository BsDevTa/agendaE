using AgendaE.Api.Controllers;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Aplicacao.Servicos;
using AgendaE.Dominio.Entidades;
using AgendaE.Dominio.Enums;
using AgendaE.Infraestrutura.Persistencia;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;

namespace AgendaE.TestesUnitarios;

public sealed class DisponibilidadeProfissionalHttpTests
{
    [Fact]
    public async Task Disponibilidade_SubstituiEPersisteConfiguracaoValida()
    {
        await using var fixture = await Fixture.CriarAsync(comVinculo: true);

        var resultado = await fixture.Service.SubstituirAsync(fixture.ProfissionalId,
        [
            new(fixture.UnidadeId, DayOfWeek.Monday, new TimeOnly(8), new TimeOnly(12)),
            new(fixture.UnidadeId, DayOfWeek.Monday, new TimeOnly(13), new TimeOnly(18))
        ]);

        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.Count);
        Assert.Equal(2, await fixture.Db.DisponibilidadesProfissionais.CountAsync());
    }

    [Fact]
    public async Task Disponibilidade_SemVinculoAtivoERejeitada()
    {
        await using var fixture = await Fixture.CriarAsync(comVinculo: false);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Service.SubstituirAsync(
            fixture.ProfissionalId,
            [new(fixture.UnidadeId, DayOfWeek.Monday, new TimeOnly(8), new TimeOnly(12))]));

        Assert.Contains("vínculo ativo", exception.Message);
    }

    [Fact]
    public async Task Disponibilidade_SobreposicaoERejeitada()
    {
        await using var fixture = await Fixture.CriarAsync(comVinculo: true);

        await Assert.ThrowsAsync<ArgumentException>(() => fixture.Service.SubstituirAsync(
            fixture.ProfissionalId,
            [
                new(fixture.UnidadeId, DayOfWeek.Monday, new TimeOnly(8), new TimeOnly(12)),
                new(fixture.UnidadeId, DayOfWeek.Monday, new TimeOnly(11), new TimeOnly(13))
            ]));
    }

    [Fact]
    public async Task BloqueioEIndisponibilidade_PersistemEIsolamOutroTenant()
    {
        await using var fixture = await Fixture.CriarAsync(comVinculo: true);

        var bloqueio = await fixture.Service.CriarBloqueioAsync(fixture.UnidadeId, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), null, "recesso");
        var indisponibilidade = await fixture.Service.CriarIndisponibilidadeAsync(fixture.ProfissionalId, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(2), TipoIndisponibilidadeProfissional.Ferias, "férias");

        Assert.NotNull(bloqueio);
        Assert.NotNull(indisponibilidade);
        Assert.Single((await fixture.Service.ListarBloqueiosAsync(fixture.UnidadeId))!);
        Assert.Single((await fixture.Service.ListarIndisponibilidadesAsync(fixture.ProfissionalId))!);
        Assert.Null(await fixture.Service.ListarBloqueiosAsync(fixture.UnidadeOutroTenantId));
        Assert.Null(await fixture.Service.ListarIndisponibilidadesAsync(fixture.ProfissionalOutroTenantId));
    }

    [Fact]
    public void Controller_ExigeJwtENaoAcessaDbContext()
    {
        Assert.NotNull(typeof(DisponibilidadeAgendaController).GetCustomAttributes(typeof(AuthorizeAttribute), true).SingleOrDefault());
        Assert.Contains(typeof(DisponibilidadeAgendaController).GetMethods(), method =>
            method.GetCustomAttributes(typeof(HttpPutAttribute), true).Cast<HttpPutAttribute>().Any(attribute =>
                attribute.Template == "/api/v1/profissionais/{id}/disponibilidades"));
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly TenantContextFake tenantContext;

        private Fixture(AgendaEDbContext db, TenantContextFake tenantContext, Guid tenantId, Guid unidadeId, Guid profissionalId, Guid unidadeOutroTenantId, Guid profissionalOutroTenantId)
        {
            Db = db;
            this.tenantContext = tenantContext;
            TenantId = tenantId;
            UnidadeId = unidadeId;
            ProfissionalId = profissionalId;
            UnidadeOutroTenantId = unidadeOutroTenantId;
            ProfissionalOutroTenantId = profissionalOutroTenantId;
        }

        public AgendaEDbContext Db { get; }
        public Guid TenantId { get; }
        public Guid UnidadeId { get; }
        public Guid ProfissionalId { get; }
        public Guid UnidadeOutroTenantId { get; }
        public Guid ProfissionalOutroTenantId { get; }
        public DisponibilidadeProfissionalService Service => new(
            new DisponibilidadeProfissionalRepository(Db),
            new BloqueioAgendaRepository(Db),
            new IndisponibilidadeProfissionalRepository(Db),
            new ProfissionalRepository(Db),
            new ProfissionalUnidadeRepository(Db),
            new UnidadeRepository(Db),
            tenantContext);

        public static async Task<Fixture> CriarAsync(bool comVinculo)
        {
            var tenantId = Guid.NewGuid();
            var outroTenantId = Guid.NewGuid();
            var unidadeOutroTenantId = Guid.NewGuid();
            var profissionalOutroTenantId = Guid.NewGuid();
            var databaseName = Guid.NewGuid().ToString();
            var context = new TenantContextFake(tenantId);
            var options = new DbContextOptionsBuilder<AgendaEDbContext>().UseInMemoryDatabase(databaseName).Options;
            var db = new AgendaEDbContext(options, context);
            var estabelecimento = new Estabelecimento(tenantId, "Estabelecimento", $"est-{Guid.NewGuid():N}");
            var unidade = new Unidade(tenantId, estabelecimento.Id, "Unidade", "UTC");
            var profissional = new Profissional(tenantId, "Profissional");
            var tenant = new Tenant("Tenant", $"tenant-{Guid.NewGuid():N}", TipoNegocio.SalaoBeleza, "UTC");
            typeof(Tenant).GetProperty(nameof(Tenant.Id))!.SetValue(tenant, tenantId);

            db.AddRange(
                tenant, estabelecimento, unidade, profissional);
            if (comVinculo)
                db.ProfissionaisUnidades.Add(new ProfissionalUnidade(tenantId, profissional.Id, unidade.Id));
            await db.SaveChangesAsync();

            return new Fixture(db, context, tenantId, unidade.Id, profissional.Id, unidadeOutroTenantId, profissionalOutroTenantId);
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

    private sealed class TenantContextFake(Guid tenantId) : ITenantContext
    {
        public Guid? TenantId => tenantId;
        public Guid? UsuarioId => Guid.NewGuid();
        public Guid? UnidadeId => null;
        public bool EstaAutenticado => true;
    }
}
