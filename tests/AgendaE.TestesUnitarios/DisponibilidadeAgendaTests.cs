using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Aplicacao.Servicos;
using AgendaE.Dominio.Entidades;
using AgendaE.Dominio.Enums;
using AgendaE.Infraestrutura.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace AgendaE.TestesUnitarios;

public sealed class DisponibilidadeAgendaTests
{
    private static readonly DateOnly Segunda = new(2026, 3, 2);
    private static readonly DateTimeOffset Inicio = new(2026, 3, 2, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Unidade_IntervaloTotalmenteDentroDoHorarioEstaDisponivel()
    {
        await using var fixture = await Fixture.CriarAsync();
        var resultado = await fixture.Verificar(Inicio, Inicio.AddHours(1));
        Assert.True(resultado.Disponivel);
    }

    [Fact]
    public async Task Unidade_IntervaloComecandoAntesDoHorarioEstaIndisponivel()
    {
        await using var fixture = await Fixture.CriarAsync();
        var resultado = await fixture.Verificar(Inicio.AddHours(-3), Inicio.AddMinutes(-30));
        Assert.Equal(MotivoIndisponibilidadeAgenda.ForaDoHorarioDaUnidade, resultado.Motivo);
    }

    [Fact]
    public async Task Unidade_IntervaloTerminandoDepoisDoHorarioEstaIndisponivel()
    {
        await using var fixture = await Fixture.CriarAsync();
        var resultado = await fixture.Verificar(new DateTimeOffset(2026, 3, 2, 11, 30, 0, TimeSpan.Zero), new DateTimeOffset(2026, 3, 2, 12, 30, 0, TimeSpan.Zero));
        Assert.Equal(MotivoIndisponibilidadeAgenda.ForaDoHorarioDaUnidade, resultado.Motivo);
    }

    [Fact]
    public async Task Unidade_IntervaloAtravessandoDoisPeriodosEstaIndisponivel()
    {
        await using var fixture = await Fixture.CriarAsync();
        var resultado = await fixture.Verificar(new DateTimeOffset(2026, 3, 2, 11, 30, 0, TimeSpan.Zero), new DateTimeOffset(2026, 3, 2, 14, 30, 0, TimeSpan.Zero));
        Assert.Equal(MotivoIndisponibilidadeAgenda.ForaDoHorarioDaUnidade, resultado.Motivo);
    }

    [Fact]
    public async Task Profissional_ComDisponibilidadeRecorrenteEstaDisponivel()
    {
        await using var fixture = await Fixture.CriarAsync();
        Assert.True((await fixture.Verificar(Inicio, Inicio.AddHours(1))).Disponivel);
    }

    [Fact]
    public async Task Profissional_AssociadoAUnidadesAEBPodeAtenderNasDuas()
    {
        await using var fixture = await Fixture.CriarAsync();

        Assert.Contains(await fixture.Db.ProfissionaisUnidades.ToListAsync(), x =>
            x.TenantId == fixture.TenantId && x.ProfissionalId == fixture.ProfissionalId && x.UnidadeId == fixture.UnidadeId);
        Assert.Contains(await fixture.Db.ProfissionaisUnidades.ToListAsync(), x =>
            x.TenantId == fixture.TenantId && x.ProfissionalId == fixture.ProfissionalId && x.UnidadeId == fixture.SegundaUnidadeId);
        Assert.True((await fixture.Verificar(Inicio, Inicio.AddHours(1))).Disponivel);
        Assert.True((await fixture.Verificar(Inicio, Inicio.AddHours(1), unidadeId: fixture.SegundaUnidadeId)).Disponivel);
    }

    [Fact]
    public async Task ProfissionalUnidade_ParProfissionalUnidadeTemRestricaoUnicaTenantAware()
    {
        await using var fixture = await Fixture.CriarAsync();
        var entityType = fixture.Db.Model.FindEntityType(typeof(ProfissionalUnidade))!;
        var chave = entityType.GetKeys()
            .Single(x => x.Properties.Select(p => p.Name).SequenceEqual(["TenantId", "ProfissionalId", "UnidadeId"]));

        Assert.NotSame(entityType.FindPrimaryKey(), chave);
    }

    [Fact]
    public async Task ProfissionalUnidade_ImpoeFksCompostasDoMesmoTenant()
    {
        await using var fixture = await Fixture.CriarAsync();
        var fks = fixture.Db.Model.FindEntityType(typeof(ProfissionalUnidade))!.GetForeignKeys();

        Assert.Contains(fks, fk => fk.PrincipalEntityType.ClrType == typeof(Profissional) &&
            fk.Properties.Select(x => x.Name).SequenceEqual(["TenantId", "ProfissionalId"]) &&
            fk.DeleteBehavior == DeleteBehavior.Restrict);
        Assert.Contains(fks, fk => fk.PrincipalEntityType.ClrType == typeof(Unidade) &&
            fk.Properties.Select(x => x.Name).SequenceEqual(["TenantId", "UnidadeId"]) &&
            fk.DeleteBehavior == DeleteBehavior.Restrict);
    }

    [Fact]
    public async Task Disponibilidade_ExigeAssociacaoAtivaEntreProfissionalEUnidade()
    {
        await using var fixture = await Fixture.CriarAsync();

        var resultado = await fixture.Verificar(Inicio, Inicio.AddHours(1), unidadeId: fixture.UnidadeSemAssociacaoId);

        Assert.Equal(MotivoIndisponibilidadeAgenda.ProfissionalIndisponivel, resultado.Motivo);
    }

    [Fact]
    public async Task Disponibilidade_TemFkCompostaParaAssociacaoProfissionalUnidade()
    {
        await using var fixture = await Fixture.CriarAsync();
        var fk = fixture.Db.Model.FindEntityType(typeof(DisponibilidadeProfissional))!.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(ProfissionalUnidade));

        Assert.Equal(["TenantId", "ProfissionalId", "UnidadeId"], fk.Properties.Select(x => x.Name));
        Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior);
    }

    [Fact]
    public async Task Reserva_RejeitaProfissionalSemVinculoComUnidadeSolicitada()
    {
        await using var fixture = await Fixture.CriarAsync();
        var servico = new Servico(fixture.TenantId, "Atendimento", 60, 50m);
        var agendamentos = new AgendamentoRepoFake();
        var reserva = new ReservaAgendamentoService(
            new TenantContextFake(fixture.TenantId), new ServicoRepoFake(servico),
            new DisponibilidadeAgendaQuery(fixture.Db), agendamentos);

        await Assert.ThrowsAsync<InvalidOperationException>(() => reserva.ReservarAsync(
            fixture.UnidadeSemAssociacaoId, fixture.ProfissionalId, fixture.ClienteId, servico.Id, Inicio));
        Assert.Empty(agendamentos.Adicionados);
    }

    [Fact]
    public async Task Reserva_PersisteAgendamentoComAssociacaoProfissionalUnidadeValida()
    {
        await using var fixture = await Fixture.CriarAsync();
        var servico = new Servico(fixture.TenantId, "Atendimento", 60, 50m);
        var agendamentos = new AgendamentoRepoFake();
        var reserva = new ReservaAgendamentoService(
            new TenantContextFake(fixture.TenantId), new ServicoRepoFake(servico),
            new DisponibilidadeAgendaQuery(fixture.Db), agendamentos);

        await reserva.ReservarAsync(fixture.UnidadeId, fixture.ProfissionalId, fixture.ClienteId, servico.Id, Inicio);

        Assert.Single(agendamentos.Adicionados);
    }

    [Fact]
    public async Task Estabelecimento_PossuiFkRestritivaParaTenant()
    {
        await using var fixture = await Fixture.CriarAsync();
        AssertTenantForeignKey<Estabelecimento>(fixture.Db);
    }

    [Fact]
    public async Task UsuarioTenant_PossuiFkRestritivaParaTenant()
    {
        await using var fixture = await Fixture.CriarAsync();
        AssertTenantForeignKey<UsuarioTenant>(fixture.Db);
    }

    [Fact]
    public async Task ModuloTenant_PossuiFkRestritivaParaTenant()
    {
        await using var fixture = await Fixture.CriarAsync();
        AssertTenantForeignKey<ModuloTenant>(fixture.Db);
    }

    private static void AssertTenantForeignKey<TEntity>(AgendaEDbContext db) where TEntity : class
    {
        var fk = db.Model.FindEntityType(typeof(TEntity))!.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(Tenant));
        Assert.Equal(["TenantId"], fk.Properties.Select(x => x.Name));
        Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior);
    }

    [Fact]
    public async Task Profissional_ForaDoHorarioRecorrenteEstaIndisponivel()
    {
        await using var fixture = await Fixture.CriarAsync(semHorarioProfissional: true);
        var resultado = await fixture.Verificar(Inicio, Inicio.AddHours(1));
        Assert.Equal(MotivoIndisponibilidadeAgenda.ProfissionalIndisponivel, resultado.Motivo);
    }

    [Fact]
    public async Task ProfissionalDeOutroTenant_ERejeitado()
    {
        await using var fixture = await Fixture.CriarAsync();
        var resultado = await fixture.Verificar(Inicio, Inicio.AddHours(1), profissionalId: fixture.ProfissionalOutroTenantId);
        Assert.Equal(MotivoIndisponibilidadeAgenda.ProfissionalInexistenteOuInativo, resultado.Motivo);
    }

    [Fact]
    public async Task Bloqueio_SemSobreposicaoNaoImpedeReserva()
    {
        await using var fixture = await Fixture.CriarAsync();
        fixture.Db.BloqueiosAgenda.Add(new BloqueioAgenda(fixture.TenantId, fixture.UnidadeId, Inicio.AddHours(2), Inicio.AddHours(3)));
        await fixture.Db.SaveChangesAsync();
        Assert.True((await fixture.Verificar(Inicio, Inicio.AddHours(1))).Disponivel);
    }

    [Fact]
    public async Task BloqueioComSobreposicao_ImpedeReserva()
    {
        await using var fixture = await Fixture.CriarAsync();
        fixture.Db.BloqueiosAgenda.Add(new BloqueioAgenda(fixture.TenantId, fixture.UnidadeId, Inicio.AddMinutes(30), Inicio.AddHours(2)));
        await fixture.Db.SaveChangesAsync();
        var resultado = await fixture.Verificar(Inicio, Inicio.AddHours(1));
        Assert.Equal(MotivoIndisponibilidadeAgenda.Bloqueio, resultado.Motivo);
    }

    [Fact]
    public async Task BloqueioDeUnidade_ImpedeQualquerProfissionalDaUnidade()
    {
        await using var fixture = await Fixture.CriarAsync();
        fixture.Db.BloqueiosAgenda.Add(new BloqueioAgenda(fixture.TenantId, fixture.UnidadeId, Inicio.AddMinutes(10), Inicio.AddMinutes(20)));
        await fixture.Db.SaveChangesAsync();
        var resultado = await fixture.Verificar(Inicio, Inicio.AddHours(1), profissionalId: fixture.OutroProfissionalId);
        Assert.Equal(MotivoIndisponibilidadeAgenda.Bloqueio, resultado.Motivo);
    }

    [Fact]
    public async Task BloqueioEspecifico_NaoImpedeOutroProfissional()
    {
        await using var fixture = await Fixture.CriarAsync();
        fixture.Db.BloqueiosAgenda.Add(new BloqueioAgenda(fixture.TenantId, fixture.UnidadeId, Inicio.AddMinutes(10), Inicio.AddMinutes(20), fixture.ProfissionalId));
        await fixture.Db.SaveChangesAsync();
        Assert.True((await fixture.Verificar(Inicio, Inicio.AddHours(1), profissionalId: fixture.OutroProfissionalId)).Disponivel);
    }

    [Theory]
    [InlineData(TipoIndisponibilidadeProfissional.Folga)]
    [InlineData(TipoIndisponibilidadeProfissional.Ferias)]
    public async Task IndisponibilidadeSobreposta_ImpedeReserva(TipoIndisponibilidadeProfissional tipo)
    {
        await using var fixture = await Fixture.CriarAsync();
        fixture.Db.IndisponibilidadesProfissionais.Add(new IndisponibilidadeProfissional(
            fixture.TenantId, fixture.ProfissionalId, Inicio.AddMinutes(15), Inicio.AddDays(2), tipo));
        await fixture.Db.SaveChangesAsync();
        var resultado = await fixture.Verificar(Inicio, Inicio.AddHours(1));
        Assert.Equal(MotivoIndisponibilidadeAgenda.IndisponibilidadeProfissional, resultado.Motivo);
        Assert.Equal(tipo, resultado.TipoIndisponibilidade);
    }

    [Fact]
    public async Task ForaDoPeriodoDeIndisponibilidade_PermiteReserva()
    {
        await using var fixture = await Fixture.CriarAsync();
        fixture.Db.IndisponibilidadesProfissionais.Add(new IndisponibilidadeProfissional(
            fixture.TenantId, fixture.ProfissionalId, Inicio.AddHours(2), Inicio.AddHours(3), TipoIndisponibilidadeProfissional.Folga));
        await fixture.Db.SaveChangesAsync();
        Assert.True((await fixture.Verificar(Inicio, Inicio.AddHours(1))).Disponivel);
    }

    [Fact]
    public async Task UnidadeDeOutroTenant_ERejeitada()
    {
        await using var fixture = await Fixture.CriarAsync();
        var resultado = await fixture.Verificar(Inicio, Inicio.AddHours(1), unidadeId: fixture.UnidadeOutroTenantId);
        Assert.Equal(MotivoIndisponibilidadeAgenda.UnidadeInexistenteOuInativa, resultado.Motivo);
    }

    [Fact]
    public async Task ExcecaoDeHorario_SubstituiHorarioRecorrenteDaUnidade()
    {
        await using var fixture = await Fixture.CriarAsync();
        fixture.Db.ExcecoesHorarioUnidade.Add(new ExcecaoHorarioUnidade(
            fixture.TenantId, fixture.UnidadeId, Segunda, new TimeOnly(8, 0), new TimeOnly(9, 0)));
        await fixture.Db.SaveChangesAsync();
        var resultado = await fixture.Verificar(Inicio, Inicio.AddMinutes(30));
        Assert.Equal(MotivoIndisponibilidadeAgenda.ForaDoHorarioDaUnidade, resultado.Motivo);
    }

    [Fact]
    public async Task ExcecaoPodeAbrirUnidadeEmDiaNormalmenteFechado()
    {
        await using var fixture = await Fixture.CriarAsync();
        var domingo = new DateOnly(2026, 3, 8);
        fixture.Db.ExcecoesHorarioUnidade.Add(new ExcecaoHorarioUnidade(
            fixture.TenantId, fixture.UnidadeId, domingo, new TimeOnly(10, 0), new TimeOnly(14, 0)));
        await fixture.Db.SaveChangesAsync();
        var inicio = new DateTimeOffset(2026, 3, 8, 11, 0, 0, TimeSpan.Zero);
        Assert.True((await fixture.Verificar(inicio, inicio.AddHours(1))).Disponivel);
    }

    [Fact]
    public async Task ExcecaoDeFechamento_SobrepoeHorarioRecorrente()
    {
        await using var fixture = await Fixture.CriarAsync();
        fixture.Db.ExcecoesHorarioUnidade.Add(new ExcecaoHorarioUnidade(
            fixture.TenantId, fixture.UnidadeId, Segunda, null, null, fechada: true));
        await fixture.Db.SaveChangesAsync();
        var resultado = await fixture.Verificar(Inicio, Inicio.AddHours(1));
        Assert.Equal(MotivoIndisponibilidadeAgenda.ForaDoHorarioDaUnidade, resultado.Motivo);
    }

    [Theory]
    [InlineData(false, MotivoIndisponibilidadeAgenda.ForaDoHorarioDaUnidade)]
    [InlineData(true, MotivoIndisponibilidadeAgenda.ProfissionalIndisponivel)]
    public async Task Reserva_RejeitaForaDaDisponibilidade(bool semHorarioProfissional, MotivoIndisponibilidadeAgenda motivo)
    {
        await using var fixture = await Fixture.CriarAsync(semHorarioProfissional);
        var agendamentos = new AgendamentoRepoFake();
        var servico = new Servico(fixture.TenantId, "Atendimento", 60, 50m);
        var reserva = new ReservaAgendamentoService(
            new TenantContextFake(fixture.TenantId),
            new ServicoRepoFake(servico),
            new DisponibilidadeAgendaQuery(fixture.Db),
            agendamentos);
        var inicio = semHorarioProfissional ? Inicio : Inicio.AddHours(-3);

        var excecao = await Assert.ThrowsAsync<InvalidOperationException>(() => reserva.ReservarAsync(
            fixture.UnidadeId, fixture.ProfissionalId, fixture.ClienteId, servico.Id, inicio));
        Assert.Contains(motivo.ToString(), excecao.Message);
        Assert.Empty(agendamentos.Adicionados);
    }

    [Fact]
    public async Task Reserva_RejeitaBloqueioReal()
    {
        await using var fixture = await Fixture.CriarAsync();
        fixture.Db.BloqueiosAgenda.Add(new BloqueioAgenda(fixture.TenantId, fixture.UnidadeId, Inicio, Inicio.AddHours(2)));
        await fixture.Db.SaveChangesAsync();
        await AssertReservaRejeitada(fixture);
    }

    [Fact]
    public async Task Reserva_RejeitaFeriasOuFolgaReal()
    {
        await using var fixture = await Fixture.CriarAsync();
        fixture.Db.IndisponibilidadesProfissionais.Add(new IndisponibilidadeProfissional(
            fixture.TenantId, fixture.ProfissionalId, Inicio, Inicio.AddDays(3), TipoIndisponibilidadeProfissional.Ferias));
        await fixture.Db.SaveChangesAsync();
        await AssertReservaRejeitada(fixture);
    }

    [Fact]
    public async Task Reserva_RejeitaConflitoRealUsandoFimCalculado()
    {
        await using var fixture = await Fixture.CriarAsync();
        var servico = new Servico(fixture.TenantId, "Atendimento", 60, 50m);
        fixture.Db.Servicos.Add(servico);
        fixture.Db.Agendamentos.Add(new Agendamento(fixture.TenantId, fixture.UnidadeId, fixture.ProfissionalId,
            fixture.ClienteId, servico.Id, Inicio.AddMinutes(30), Inicio.AddMinutes(90)));
        await fixture.Db.SaveChangesAsync();
        var agendamentos = new AgendamentoRepoFake();
        var reserva = new ReservaAgendamentoService(
            new TenantContextFake(fixture.TenantId), new ServicoRepoFake(servico),
            new DisponibilidadeAgendaQuery(fixture.Db), agendamentos);

        await Assert.ThrowsAsync<HorarioIndisponivelException>(() => reserva.ReservarAsync(
            fixture.UnidadeId, fixture.ProfissionalId, fixture.ClienteId, servico.Id, Inicio));
        Assert.Empty(agendamentos.Adicionados);
    }

    private static async Task AssertReservaRejeitada(Fixture fixture)
    {
        var servico = new Servico(fixture.TenantId, "Atendimento", 60, 50m);
        var agendamentos = new AgendamentoRepoFake();
        var reserva = new ReservaAgendamentoService(
            new TenantContextFake(fixture.TenantId), new ServicoRepoFake(servico),
            new DisponibilidadeAgendaQuery(fixture.Db), agendamentos);
        await Assert.ThrowsAsync<InvalidOperationException>(() => reserva.ReservarAsync(
            fixture.UnidadeId, fixture.ProfissionalId, fixture.ClienteId, servico.Id, Inicio));
        Assert.Empty(agendamentos.Adicionados);
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private Fixture(AgendaEDbContext db, AgendaEDbContext dbOutroTenant, Guid tenantId, Guid unidadeId,
            Guid segundaUnidadeId, Guid unidadeSemAssociacaoId, Guid profissionalId, Guid outroProfissionalId,
            Guid clienteId, Guid unidadeOutroTenantId, Guid profissionalOutroTenantId)
        {
            Db = db;
            DbOutroTenant = dbOutroTenant;
            TenantId = tenantId;
            UnidadeId = unidadeId;
            SegundaUnidadeId = segundaUnidadeId;
            UnidadeSemAssociacaoId = unidadeSemAssociacaoId;
            ProfissionalId = profissionalId;
            OutroProfissionalId = outroProfissionalId;
            ClienteId = clienteId;
            UnidadeOutroTenantId = unidadeOutroTenantId;
            ProfissionalOutroTenantId = profissionalOutroTenantId;
        }

        public AgendaEDbContext Db { get; }
        private AgendaEDbContext DbOutroTenant { get; }
        public Guid TenantId { get; }
        public Guid UnidadeId { get; }
        public Guid SegundaUnidadeId { get; }
        public Guid UnidadeSemAssociacaoId { get; }
        public Guid ProfissionalId { get; }
        public Guid OutroProfissionalId { get; }
        public Guid ClienteId { get; }
        public Guid UnidadeOutroTenantId { get; }
        public Guid ProfissionalOutroTenantId { get; }

        public static async Task<Fixture> CriarAsync(bool semHorarioProfissional = false)
        {
            var tenantId = Guid.NewGuid();
            var databaseName = Guid.NewGuid().ToString();
            var options = new DbContextOptionsBuilder<AgendaEDbContext>().UseInMemoryDatabase(databaseName).Options;
            var db = new AgendaEDbContext(options, new TenantContextFake(tenantId));
            var tenant = new Tenant("Tenant", $"t-{Guid.NewGuid():N}", TipoNegocio.SalaoBeleza, "UTC");
            typeof(Tenant).GetProperty(nameof(Tenant.Id))!.SetValue(tenant, tenantId);
            var estabelecimento = new Estabelecimento(tenantId, "Estabelecimento", "principal");
            var unidade = new Unidade(tenantId, estabelecimento.Id, "Unidade", "UTC");
            var segundaUnidade = new Unidade(tenantId, estabelecimento.Id, "Segunda unidade", "UTC");
            var unidadeSemAssociacao = new Unidade(tenantId, estabelecimento.Id, "Sem associacao", "UTC");
            var profissional = new Profissional(tenantId, "Profissional");
            var outroProfissional = new Profissional(tenantId, "Outro profissional");
            var cliente = new Cliente(tenantId, "Cliente");

            db.AddRange(tenant, estabelecimento, unidade, segundaUnidade, unidadeSemAssociacao,
                profissional, outroProfissional, cliente,
                new ProfissionalUnidade(tenantId, profissional.Id, unidade.Id),
                new ProfissionalUnidade(tenantId, profissional.Id, segundaUnidade.Id),
                new ProfissionalUnidade(tenantId, outroProfissional.Id, unidade.Id));
            db.HorariosFuncionamentoUnidade.AddRange(
                new HorarioFuncionamentoUnidade(tenantId, unidade.Id, DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(12, 0)),
                new HorarioFuncionamentoUnidade(tenantId, unidade.Id, DayOfWeek.Monday, new TimeOnly(14, 0), new TimeOnly(18, 0)),
                new HorarioFuncionamentoUnidade(tenantId, segundaUnidade.Id, DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(12, 0)),
                new HorarioFuncionamentoUnidade(tenantId, segundaUnidade.Id, DayOfWeek.Monday, new TimeOnly(14, 0), new TimeOnly(18, 0)));
            if (!semHorarioProfissional)
            {
                foreach (var profissionalId in new[] { profissional.Id, outroProfissional.Id })
                {
                    db.DisponibilidadesProfissionais.AddRange(
                        new DisponibilidadeProfissional(tenantId, profissionalId, unidade.Id, DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(12, 0)),
                        new DisponibilidadeProfissional(tenantId, profissionalId, unidade.Id, DayOfWeek.Monday, new TimeOnly(14, 0), new TimeOnly(18, 0)));
                }
                db.DisponibilidadesProfissionais.AddRange(
                    new DisponibilidadeProfissional(tenantId, profissional.Id, segundaUnidade.Id, DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(12, 0)),
                    new DisponibilidadeProfissional(tenantId, profissional.Id, segundaUnidade.Id, DayOfWeek.Monday, new TimeOnly(14, 0), new TimeOnly(18, 0)));
            }
            db.DisponibilidadesProfissionais.Add(new DisponibilidadeProfissional(
                tenantId, profissional.Id, unidade.Id, DayOfWeek.Sunday, new TimeOnly(8, 0), new TimeOnly(16, 0)));
            await db.SaveChangesAsync();

            var outroTenantId = Guid.NewGuid();
            var dbOutroTenant = new AgendaEDbContext(options, new TenantContextFake(outroTenantId));
            var outroTenant = new Tenant("Outro Tenant", $"t-{Guid.NewGuid():N}", TipoNegocio.SalaoBeleza, "UTC");
            typeof(Tenant).GetProperty(nameof(Tenant.Id))!.SetValue(outroTenant, outroTenantId);
            var outroEstabelecimento = new Estabelecimento(outroTenantId, "Outro estabelecimento", "outro");
            var outraUnidade = new Unidade(outroTenantId, outroEstabelecimento.Id, "Outra unidade", "UTC");
            var outroProfissionalTenant = new Profissional(outroTenantId, "Outro profissional");
            dbOutroTenant.AddRange(outroTenant, outroEstabelecimento, outraUnidade, outroProfissionalTenant,
                new ProfissionalUnidade(outroTenantId, outroProfissionalTenant.Id, outraUnidade.Id));
            await dbOutroTenant.SaveChangesAsync();

            return new Fixture(db, dbOutroTenant, tenantId, unidade.Id, segundaUnidade.Id, unidadeSemAssociacao.Id,
                profissional.Id, outroProfissional.Id, cliente.Id, outraUnidade.Id, outroProfissionalTenant.Id);
        }

        public Task<ResultadoDisponibilidade> Verificar(DateTimeOffset inicio, DateTimeOffset fim,
            Guid? unidadeId = null, Guid? profissionalId = null) =>
            new DisponibilidadeAgendaQuery(Db).VerificarAsync(
                TenantId, unidadeId ?? UnidadeId, profissionalId ?? ProfissionalId, inicio, fim);

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await DbOutroTenant.DisposeAsync();
        }
    }

    private sealed class TenantContextFake(Guid tenantId) : ITenantContext
    {
        public Guid? TenantId => tenantId;
        public Guid? UsuarioId => null;
        public Guid? UnidadeId => null;
        public bool EstaAutenticado => true;
    }

    private sealed class ServicoRepoFake(Servico servico) : IServicoRepository
    {
        public Task<IReadOnlyList<Servico>> ListarAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Servico>>([servico]);

        public Task<Servico?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<Servico?>(servico.Id == id ? servico : null);

        public Task AdicionarAsync(Servico servico, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<Servico?> ObterAtivoAsync(Guid tenantId, Guid servicoId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Servico?>(servico.TenantId == tenantId && servico.Id == servicoId ? servico : null);
    }

    private sealed class AgendamentoRepoFake : IAgendamentoRepository
    {
        public List<Agendamento> Adicionados { get; } = [];
        public Task<IReadOnlyList<Agendamento>> ListarAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Agendamento>>(Adicionados);
        public Task<Agendamento?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Adicionados.SingleOrDefault(x => x.Id == id));

        public Task<IReadOnlyList<Agendamento>> ListarPorClienteAsync(Guid clienteId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Agendamento>>(Adicionados.Where(x => x.ClienteId == clienteId).ToList());

        public Task<Agendamento?> ObterPorIdEClienteAsync(Guid id, Guid clienteId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Adicionados.SingleOrDefault(x => x.Id == id && x.ClienteId == clienteId));

        public Task<bool> ExisteConflitoAsync(Guid tenantId, Guid unidadeId, Guid profissionalId, DateTimeOffset inicio,
            DateTimeOffset fim, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task AdicionarAsync(Agendamento agendamento, CancellationToken cancellationToken = default)
        {
            Adicionados.Add(agendamento);
            return Task.CompletedTask;
        }
        public Task SalvarAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
