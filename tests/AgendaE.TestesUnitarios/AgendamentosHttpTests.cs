using AgendaE.Api.Controllers;
using AgendaE.Dominio.Entidades;
using AgendaE.Dominio.Enums;
using AgendaE.Infraestrutura.Seguranca;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

namespace AgendaE.TestesUnitarios;

public sealed class AgendamentosHttpTests
{
    [Fact]
    public void Controller_ExigeJwtEmTodosOsEndpoints()
    {
        var endpoints = typeof(AgendamentosController).GetMethods()
            .Where(x => x.DeclaringType == typeof(AgendamentosController) && x.IsPublic);

        Assert.NotEmpty(endpoints);
        Assert.All(endpoints, endpoint =>
            Assert.NotEmpty(endpoint.GetCustomAttributes(typeof(HttpMethodAttribute), true)));
        Assert.NotNull(typeof(AgendamentosController).GetCustomAttributes(typeof(AuthorizeAttribute), true).SingleOrDefault());
    }

    [Fact]
    public void PoliticaAgendamentos_RestringeClienteEPermitePerfisOperacionais()
    {
        var perfisOperacionais = new[] { PerfilSistema.Proprietario, PerfilSistema.Administrador, PerfilSistema.Recepcao };
        foreach (var perfil in perfisOperacionais)
        {
            Assert.True(PoliticaPermissoes.Tem(perfil, Permissoes.AgendaVisualizar));
            Assert.True(PoliticaPermissoes.Tem(perfil, Permissoes.AgendaCriar));
            Assert.True(PoliticaPermissoes.Tem(perfil, Permissoes.AgendaAlterar));
        }

        Assert.True(PoliticaPermissoes.Tem(PerfilSistema.Profissional, Permissoes.AgendaVisualizar));
        Assert.True(PoliticaPermissoes.Tem(PerfilSistema.Profissional, Permissoes.AgendaAlterar));
        Assert.False(PoliticaPermissoes.Tem(PerfilSistema.Profissional, Permissoes.AgendaCriar));
        Assert.False(PoliticaPermissoes.Tem(PerfilSistema.Cliente, Permissoes.AgendaVisualizar));
        Assert.False(PoliticaPermissoes.Tem(PerfilSistema.Cliente, Permissoes.AgendaCriar));
        Assert.False(PoliticaPermissoes.Tem(PerfilSistema.Cliente, Permissoes.AgendaAlterar));
        Assert.False(PoliticaPermissoes.Tem(PerfilSistema.Cliente, Permissoes.AgendaCancelar));
        Assert.True(PoliticaPermissoes.Tem(PerfilSistema.Cliente, Permissoes.ClienteCatalogoVisualizar));
        Assert.True(PoliticaPermissoes.Tem(PerfilSistema.Cliente, Permissoes.ClienteDisponibilidadeVisualizar));
        Assert.True(PoliticaPermissoes.Tem(PerfilSistema.Cliente, Permissoes.ClienteAgendamentosVisualizar));
        Assert.True(PoliticaPermissoes.Tem(PerfilSistema.Cliente, Permissoes.ClienteAgendamentosCriar));
        Assert.True(PoliticaPermissoes.Tem(PerfilSistema.Cliente, Permissoes.ClienteAgendamentosCancelar));
        Assert.False(PoliticaPermissoes.Tem(PerfilSistema.Proprietario, Permissoes.ClienteAgendamentosCriar));
    }

    [Fact]
    public void Agendamento_CancelamentoEConclusaoSaoTransicoesExplicitas()
    {
        var agendamento = new Agendamento(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1));
        agendamento.Concluir();
        Assert.Equal(StatusAgendamento.Concluido, agendamento.Status);
        Assert.Throws<InvalidOperationException>(agendamento.Cancelar);

        var cancelado = new Agendamento(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1));
        cancelado.Cancelar();
        Assert.Equal(StatusAgendamento.Cancelado, cancelado.Status);
        Assert.Throws<InvalidOperationException>(cancelado.Concluir);
    }

    [Fact]
    public void PerfilCliente_RecebeSomentePermissoesDeAutoatendimento()
    {
        var permissoesCliente = new[]
        {
            Permissoes.ClienteCatalogoVisualizar,
            Permissoes.ClienteDisponibilidadeVisualizar,
            Permissoes.ClienteAgendamentosVisualizar,
            Permissoes.ClienteAgendamentosCriar,
            Permissoes.ClienteAgendamentosCancelar
        };
        Assert.All(permissoesCliente, permissao => Assert.True(PoliticaPermissoes.Tem(PerfilSistema.Cliente, permissao)));
        Assert.False(PoliticaPermissoes.Tem(PerfilSistema.Cliente, Permissoes.AgendaCriar));
        Assert.False(PoliticaPermissoes.Tem(PerfilSistema.Cliente, Permissoes.AgendaVisualizar));
        Assert.True(PoliticaPermissoes.Tem(PerfilSistema.Administrador, Permissoes.AgendaConfiguracaoAlterar));
        Assert.True(PoliticaPermissoes.Tem(PerfilSistema.Proprietario, Permissoes.AgendaConfiguracaoAlterar));
        Assert.False(PoliticaPermissoes.Tem(PerfilSistema.Recepcao, Permissoes.AgendaConfiguracaoAlterar));
        Assert.False(PoliticaPermissoes.Tem(PerfilSistema.Cliente, Permissoes.AgendaConfiguracaoAlterar));
    }

    [Fact]
    public void Tenant_UsaIntervaloPadraoDeQuinzeMinutosEValidaConfiguracao()
    {
        var tenant = new Tenant("Agenda", "agenda-teste", TipoNegocio.SalaoBeleza);
        Assert.Equal(15, tenant.IntervaloAgendamentoMinutos);
        foreach (var minutos in new[] { 5, 10, 12, 15, 20, 30, 60 })
        {
            tenant.AtualizarIntervaloAgendamento(minutos);
            Assert.Equal(minutos, tenant.IntervaloAgendamentoMinutos);
        }
        foreach (var minutos in new[] { 0, 6, 7, 240 })
            Assert.Throws<ArgumentOutOfRangeException>(() => tenant.AtualizarIntervaloAgendamento(minutos));
    }
}
