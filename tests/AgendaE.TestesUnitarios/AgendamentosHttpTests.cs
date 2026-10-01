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
}
