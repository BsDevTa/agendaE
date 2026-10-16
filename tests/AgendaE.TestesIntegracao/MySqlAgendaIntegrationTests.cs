using System.Text.Json;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Net.Http.Json;
using AgendaE.Api.Controllers;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Aplicacao.Servicos;
using AgendaE.Dominio.Entidades;
using AgendaE.Dominio.Enums;
using AgendaE.Infraestrutura.Persistencia;
using AgendaE.Infraestrutura.Seguranca;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace AgendaE.TestesIntegracao;

public sealed class MySqlAgendaIntegrationTests
{
    [Fact]
    public async Task LoginJwt_MeRetornaContextoAutenticadoComMySqlReal()
    {
        await using var fixture = await MySqlAuthHttpFixture.CriarAsync();
        await using var api = await ApiProcess.IniciarAsync(fixture.ConnectionString);

        using var client = new HttpClient { BaseAddress = api.Address };
        var semToken = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, semToken.StatusCode);

        var loginResponse = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = fixture.Email,
            senha = fixture.Senha,
            tenantId = fixture.TenantId
        });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        Assert.False(string.IsNullOrWhiteSpace(login.AccessToken));

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        var meResponse = await client.GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var context = await meResponse.Content.ReadFromJsonAsync<AuthContextResponse>();
        Assert.NotNull(context);
        Assert.Equal(fixture.UsuarioId, context.UsuarioId);
        Assert.Equal(fixture.TenantId, context.TenantId);
        Assert.Null(context.UnidadeId);
        Assert.True(context.Autenticado);
        Assert.Equal("Usuário HTTP", context.NomeUsuario);
        Assert.Equal("Tenant de login HTTP", context.NomeTenant);
        Assert.Equal(nameof(TipoNegocio.SalaoBeleza), context.TipoNegocio);
    }

    [Fact]
    public async Task RefreshToken_LoginRotacionaUmaVezERevogaSomenteASessaoApresentada_NoMySqlReal()
    {
        await using var fixture = await MySqlAuthHttpFixture.CriarAsync(incluirClientes: true);
        await using var api = await ApiProcess.IniciarAsync(fixture.ConnectionString);
        using var client = new HttpClient { BaseAddress = api.Address };

        var loginA = await FazerLoginAsync(client, fixture);
        var loginB = await FazerLoginAsync(client, fixture);
        var loginTenantB = await FazerLoginAsync(client, fixture, tenantB: true);
        await using (var db = fixture.CriarDbContext())
        {
            var hashLoginA = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(loginA.RefreshToken)));
            var tokenPersistido = await db.RefreshTokens.SingleAsync(x => x.UsuarioId == fixture.UsuarioId && x.TokenHash == hashLoginA);
            Assert.NotEqual(loginA.RefreshToken, tokenPersistido.TokenHash);
            Assert.Equal(fixture.TenantId, tokenPersistido.TenantId);
        }

        var refreshA = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = loginA.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, refreshA.StatusCode);
        var renovadoA = await refreshA.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(renovadoA);
        Assert.NotEqual(loginA.RefreshToken, renovadoA.RefreshToken);
        await using (var db = fixture.CriarDbContext())
        {
            var hashLoginA = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(loginA.RefreshToken)));
            var hashRenovadoA = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(renovadoA.RefreshToken)));
            var sessaoLogin = await db.RefreshTokens.SingleAsync(x => x.TokenHash == hashLoginA);
            var sessaoRenovada = await db.RefreshTokens.SingleAsync(x => x.TokenHash == hashRenovadoA);
            Assert.Equal(sessaoLogin.SessaoId, sessaoRenovada.SessaoId);
        }
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", renovadoA.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/auth/me")).StatusCode);
        client.DefaultRequestHeaders.Authorization = null;

        var reuse = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = loginA.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);

        var revoke = await client.PostAsJsonAsync("/api/v1/auth/revoke", new { refreshToken = renovadoA.RefreshToken });
        Assert.Equal(HttpStatusCode.NoContent, revoke.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = renovadoA.RefreshToken })).StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginA.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/auth/me")).StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", renovadoA.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/auth/me")).StatusCode);

        var refreshB = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = loginB.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, refreshB.StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginB.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/auth/me")).StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginTenantB.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/auth/me")).StatusCode);
    }

    [Fact]
    public async Task RefreshToken_DuasRenovacoesConcorrentesAceitamSomenteUma_NoMySqlReal()
    {
        await using var fixture = await MySqlAuthHttpFixture.CriarAsync();
        await using var api = await ApiProcess.IniciarAsync(fixture.ConnectionString);
        using var clientA = new HttpClient { BaseAddress = api.Address };
        using var clientB = new HttpClient { BaseAddress = api.Address };
        var login = await FazerLoginAsync(clientA, fixture);

        var respostas = await Task.WhenAll(
            clientA.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = login.RefreshToken }),
            clientB.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = login.RefreshToken }));

        Assert.Single(respostas, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(respostas, response => response.StatusCode == HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RefreshToken_RejeitaUsuarioVinculoETenantInativos_NoMySqlReal()
    {
        await using var fixture = await MySqlAuthHttpFixture.CriarAsync();
        await using var api = await ApiProcess.IniciarAsync(fixture.ConnectionString);
        using var client = new HttpClient { BaseAddress = api.Address };
        var login = await FazerLoginAsync(client, fixture);

        await using (var db = fixture.CriarDbContext())
        {
            await db.Usuarios.Where(x => x.Id == fixture.UsuarioId)
                .ExecuteUpdateAsync(update => update.SetProperty(x => x.Ativo, false));
        }
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = login.RefreshToken })).StatusCode);

        await using (var db = fixture.CriarDbContext())
        {
            await db.Usuarios.Where(x => x.Id == fixture.UsuarioId)
                .ExecuteUpdateAsync(update => update.SetProperty(x => x.Ativo, true));
            await db.UsuariosTenants.IgnoreQueryFilters().Where(x => x.UsuarioId == fixture.UsuarioId && x.TenantId == fixture.TenantId)
                .ExecuteUpdateAsync(update => update.SetProperty(x => x.Ativo, false));
        }
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = login.RefreshToken })).StatusCode);

        await using (var db = fixture.CriarDbContext())
        {
            await db.UsuariosTenants.IgnoreQueryFilters().Where(x => x.UsuarioId == fixture.UsuarioId && x.TenantId == fixture.TenantId)
                .ExecuteUpdateAsync(update => update.SetProperty(x => x.Ativo, true));
            await db.Tenants.Where(x => x.Id == fixture.TenantId)
                .ExecuteUpdateAsync(update => update.SetProperty(x => x.Ativo, false));
        }
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = login.RefreshToken })).StatusCode);
    }

    private static async Task<LoginResponse> FazerLoginAsync(HttpClient client, MySqlAuthHttpFixture fixture, bool tenantB = false)
    {
        var resposta = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = tenantB ? fixture.EmailTenantB : fixture.Email,
            senha = tenantB ? fixture.SenhaTenantB : fixture.Senha,
            tenantId = tenantB ? fixture.TenantBId : fixture.TenantId
        });
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return (await resposta.Content.ReadFromJsonAsync<LoginResponse>())!;
    }

    [Fact]
    public async Task AgendaCliente_ReservaListaIsolaEPermiteCancelarSomenteSessaoPropria_NoMySqlReal()
    {
        await using var fixture = await MySqlAuthHttpFixture.CriarAsync(
            incluirClientes: true, incluirServicos: true, incluirProfissionais: true, incluirUnidades: true);
        await using var api = await ApiProcess.IniciarAsync(fixture.ConnectionString);
        using var administrador = new HttpClient { BaseAddress = api.Address };
        using var clienteA = new HttpClient { BaseAddress = api.Address };
        using var clienteB = new HttpClient { BaseAddress = api.Address };

        var loginAdmin = await FazerLoginAsync(administrador, fixture);
        administrador.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginAdmin.AccessToken);
        var conviteResponse = await administrador.PostAsJsonAsync($"/api/v1/clientes/{fixture.ClienteId}/convites", new { });
        Assert.Equal(HttpStatusCode.Created, conviteResponse.StatusCode);
        var convite = await conviteResponse.Content.ReadFromJsonAsync<ConviteClienteResponse>();
        Assert.NotNull(convite);
        const string senhaCliente = "Agenda-Cliente-123";
        Assert.Equal(HttpStatusCode.NoContent,
            (await clienteA.PostAsJsonAsync("/api/v1/convites-clientes/aceitar", new { token = convite.Token, senha = senhaCliente })).StatusCode);

        var loginCliente = await clienteA.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = fixture.ClienteEmail, senha = senhaCliente, tenantId = fixture.TenantId
        });
        Assert.Equal(HttpStatusCode.OK, loginCliente.StatusCode);
        var tokens = await loginCliente.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(tokens);
        clienteA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        clienteB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        Assert.Equal(HttpStatusCode.OK, (await clienteA.GetAsync("/api/v1/cliente/agenda/servicos")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await clienteA.GetAsync("/api/v1/cliente/agenda/unidades")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await clienteA.GetAsync($"/api/v1/cliente/agenda/unidades/{fixture.UnidadeId}/profissionais")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await clienteA.GetAsync("/api/v1/agenda/configuracao/intervalo")).StatusCode);
        var configurarIntervalo = await administrador.PutAsJsonAsync("/api/v1/agenda/configuracao/intervalo", new { minutos = 30 });
        Assert.Equal(HttpStatusCode.OK, configurarIntervalo.StatusCode);

        Guid agendamentoOutroClienteId;
        Guid agendamentoTenantBId;
        await using (var db = fixture.CriarDbContext())
        {
            var outroCliente = new Cliente(fixture.TenantId, "Outro cliente da unidade");
            db.Clientes.Add(outroCliente);
            var outro = new Agendamento(fixture.TenantId, fixture.UnidadeId, fixture.ProfissionalId, outroCliente.Id,
                fixture.ServicoId, fixture.ProximoInicio.AddHours(2), fixture.ProximoInicio.AddHours(2).AddMinutes(30));
            db.Agendamentos.Add(outro);
            await db.SaveChangesAsync();
            agendamentoOutroClienteId = outro.Id;
        }
        await using (var db = fixture.CriarDbContextTenantB())
        {
            var outroTenant = new Agendamento(fixture.TenantBId, fixture.UnidadeTenantBId, fixture.ProfissionalTenantBId,
                fixture.ClienteTenantBId, fixture.ServicoTenantBId, fixture.ProximoInicio, fixture.ProximoInicio.AddMinutes(45));
            db.Agendamentos.Add(outroTenant);
            await db.SaveChangesAsync();
            agendamentoTenantBId = outroTenant.Id;
        }

        var data = DateOnly.FromDateTime(fixture.ProximoInicio.UtcDateTime);
        var horarios = await clienteA.GetFromJsonAsync<List<HorarioClienteDisponivel>>(
            $"/api/v1/cliente/agenda/horarios?unidadeId={fixture.UnidadeId}&servicoId={fixture.ServicoId}&profissionalId={fixture.ProfissionalId}&data={data:yyyy-MM-dd}");
        Assert.NotNull(horarios);
        Assert.Contains(horarios, x => x.Inicio == fixture.ProximoInicio);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteA.GetAsync(
            $"/api/v1/cliente/agenda/horarios?unidadeId={fixture.UnidadeId}&servicoId={fixture.ServicoTenantBId}&profissionalId={fixture.ProfissionalId}&data={data:yyyy-MM-dd}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteA.GetAsync(
            $"/api/v1/cliente/agenda/horarios?unidadeId={fixture.UnidadeTenantBId}&servicoId={fixture.ServicoId}&profissionalId={fixture.ProfissionalId}&data={data:yyyy-MM-dd}")).StatusCode);

        var reservaRequest = new
        {
            unidadeId = fixture.UnidadeId,
            servicoId = fixture.ServicoId,
            profissionalId = fixture.ProfissionalId,
            inicio = fixture.ProximoInicio,
            clienteId = fixture.ClienteTenantBId,
            tenantId = fixture.TenantBId
        };
        var horarioForaDaGrade = await clienteA.PostAsJsonAsync("/api/v1/cliente/agenda/agendamentos", new
        {
            unidadeId = fixture.UnidadeId,
            servicoId = fixture.ServicoId,
            profissionalId = fixture.ProfissionalId,
            inicio = fixture.ProximoInicio.AddMinutes(5),
            clienteId = fixture.ClienteTenantBId,
            tenantId = fixture.TenantBId
        });
        Assert.Equal(HttpStatusCode.BadRequest, horarioForaDaGrade.StatusCode);
        var respostas = await Task.WhenAll(
            clienteA.PostAsJsonAsync("/api/v1/cliente/agenda/agendamentos", reservaRequest),
            clienteB.PostAsJsonAsync("/api/v1/cliente/agenda/agendamentos", reservaRequest));
        Assert.Single(respostas, x => x.StatusCode == HttpStatusCode.Created);
        Assert.Single(respostas, x => x.StatusCode == HttpStatusCode.Conflict);
        var criadoResponse = respostas.Single(x => x.StatusCode == HttpStatusCode.Created);
        var criado = await criadoResponse.Content.ReadFromJsonAsync<AgendamentoClienteResponse>();
        Assert.NotNull(criado);
        Assert.Equal(fixture.ProximoInicio.AddMinutes(30), criado.Fim);

        await using (var db = fixture.CriarDbContext())
        {
            var persistido = await db.Agendamentos.SingleAsync(x => x.Id == criado.Id);
            Assert.Equal(fixture.ClienteId, persistido.ClienteId);
            Assert.Equal(fixture.TenantId, persistido.TenantId);
        }
        var lista = await clienteA.GetFromJsonAsync<List<AgendamentoClienteResponse>>("/api/v1/cliente/agenda/agendamentos");
        Assert.NotNull(lista);
        Assert.Single(lista);
        Assert.Equal(criado.Id, lista[0].Id);
        Assert.Equal(HttpStatusCode.NotFound,
            (await clienteA.PatchAsync($"/api/v1/cliente/agenda/agendamentos/{agendamentoOutroClienteId}/cancelar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await clienteA.PatchAsync($"/api/v1/cliente/agenda/agendamentos/{agendamentoTenantBId}/cancelar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await clienteA.PatchAsync($"/api/v1/cliente/agenda/agendamentos/{criado.Id}/cancelar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await clienteA.PatchAsync($"/api/v1/cliente/agenda/agendamentos/{criado.Id}/cancelar", null)).StatusCode);
    }

    [Fact]
    public async Task ConviteCliente_CriaContaAceitaUmaVezEPermiteLogin_NoMySqlReal()
    {
        await using var fixture = await MySqlAuthHttpFixture.CriarAsync(incluirClientes: true);
        await using var api = await ApiProcess.IniciarAsync(fixture.ConnectionString);
        using var admin = new HttpClient { BaseAddress = api.Address };
        using var cliente = new HttpClient { BaseAddress = api.Address };

        var login = await FazerLoginAsync(admin, fixture);
        admin.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        var conviteResponse = await admin.PostAsJsonAsync($"/api/v1/clientes/{fixture.ClienteId}/convites", new { });
        Assert.Equal(HttpStatusCode.Created, conviteResponse.StatusCode);
        var convite = await conviteResponse.Content.ReadFromJsonAsync<ConviteClienteResponse>();
        Assert.NotNull(convite);

        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(convite.Token)));
        await using (var db = fixture.CriarDbContext())
        {
            var persistido = await db.ConvitesClientes.SingleAsync(x => x.TokenHash == tokenHash);
            Assert.NotEqual(convite.Token, persistido.TokenHash);
            Assert.Equal(fixture.TenantId, persistido.TenantId);
            Assert.InRange(persistido.ExpiraEm - DateTimeOffset.UtcNow, TimeSpan.FromDays(6.99), TimeSpan.FromDays(7.01));
        }

        const string senha = "Cliente-Seguro-123";
        var aceite = await cliente.PostAsJsonAsync("/api/v1/convites-clientes/aceitar", new { token = convite.Token, senha });
        Assert.Equal(HttpStatusCode.NoContent, aceite.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await cliente.PostAsJsonAsync("/api/v1/convites-clientes/aceitar", new { token = convite.Token, senha })).StatusCode);

        await using (var db = fixture.CriarDbContext())
        {
            var clienteVinculado = await db.Clientes.SingleAsync(x => x.Id == fixture.ClienteId);
            Assert.NotNull(clienteVinculado.UsuarioId);
            var usuario = await db.Usuarios.SingleAsync(x => x.Id == clienteVinculado.UsuarioId);
            Assert.Equal(fixture.ClienteEmail, usuario.Email);
            Assert.NotEqual(senha, usuario.SenhaHash);
            Assert.True(await db.UsuariosTenants.AnyAsync(x => x.UsuarioId == usuario.Id && x.TenantId == fixture.TenantId && x.Perfil == PerfilSistema.Cliente));
            Assert.NotNull((await db.ConvitesClientes.SingleAsync(x => x.TokenHash == tokenHash)).UsadoEm);
        }

        var novoLogin = await cliente.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = fixture.ClienteEmail,
            senha,
            tenantId = fixture.TenantId
        });
        Assert.Equal(HttpStatusCode.OK, novoLogin.StatusCode);
    }

    [Fact]
    public async Task ConviteCliente_RegenerarRevogaAnteriorEAceitacaoConcorrenteUsaUmaVez_NoMySqlReal()
    {
        await using var fixture = await MySqlAuthHttpFixture.CriarAsync(incluirClientes: true);
        await using var api = await ApiProcess.IniciarAsync(fixture.ConnectionString);
        using var admin = new HttpClient { BaseAddress = api.Address };
        using var aceiteA = new HttpClient { BaseAddress = api.Address };
        using var aceiteB = new HttpClient { BaseAddress = api.Address };

        var login = await FazerLoginAsync(admin, fixture);
        admin.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        var primeiro = await admin.PostAsJsonAsync($"/api/v1/clientes/{fixture.ClienteId}/convites", new { });
        var conviteAntigo = (await primeiro.Content.ReadFromJsonAsync<ConviteClienteResponse>())!;
        var segundo = await admin.PostAsJsonAsync($"/api/v1/clientes/{fixture.ClienteId}/convites", new { });
        var conviteAtual = (await segundo.Content.ReadFromJsonAsync<ConviteClienteResponse>())!;
        Assert.Equal(HttpStatusCode.Created, primeiro.StatusCode);
        Assert.Equal(HttpStatusCode.Created, segundo.StatusCode);

        var tokenAntigoAindaAceito = await aceiteA.PostAsJsonAsync("/api/v1/convites-clientes/aceitar", new { token = conviteAntigo.Token, senha = "Cliente-Seguro-123" });
        Assert.Equal(HttpStatusCode.BadRequest, tokenAntigoAindaAceito.StatusCode);

        var respostas = await Task.WhenAll(
            aceiteA.PostAsJsonAsync("/api/v1/convites-clientes/aceitar", new { token = conviteAtual.Token, senha = "Cliente-Seguro-123" }),
            aceiteB.PostAsJsonAsync("/api/v1/convites-clientes/aceitar", new { token = conviteAtual.Token, senha = "Cliente-Seguro-123" }));
        Assert.Single(respostas, resposta => resposta.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(respostas, resposta => resposta.StatusCode == HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ConviteCliente_ContaExistentePrecisaEstarAutenticadaEAssociadaAoTenantConvidado_NoMySqlReal()
    {
        await using var fixture = await MySqlAuthHttpFixture.CriarAsync(incluirClientes: true);
        const string senhaExistente = "Conta-Existente-123";
        var usuarioExistente = new Usuario(fixture.ClienteEmail, "Cliente com conta");
        usuarioExistente.DefinirSenhaHash(new BcryptHashSenha().Gerar(senhaExistente));
        fixture.RegistrarUsuarioExtra(usuarioExistente.Id);
        await using (var dbTenantB = fixture.CriarDbContextTenantB())
        {
            dbTenantB.AddRange(usuarioExistente, new UsuarioTenant(fixture.TenantBId, usuarioExistente.Id, PerfilSistema.Cliente));
            await dbTenantB.SaveChangesAsync();
        }

        await using var api = await ApiProcess.IniciarAsync(fixture.ConnectionString);
        using var admin = new HttpClient { BaseAddress = api.Address };
        using var cliente = new HttpClient { BaseAddress = api.Address };
        var loginAdmin = await FazerLoginAsync(admin, fixture);
        admin.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginAdmin.AccessToken);
        var conviteResponse = await admin.PostAsJsonAsync($"/api/v1/clientes/{fixture.ClienteId}/convites", new { });
        Assert.Equal(HttpStatusCode.Created, conviteResponse.StatusCode);
        var convite = (await conviteResponse.Content.ReadFromJsonAsync<ConviteClienteResponse>())!;

        Assert.Equal(HttpStatusCode.BadRequest,
            (await cliente.PostAsJsonAsync("/api/v1/convites-clientes/aceitar", new { token = convite.Token, senha = (string?)null })).StatusCode);
        var loginExistente = await cliente.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = fixture.ClienteEmail,
            senha = senhaExistente,
            tenantId = fixture.TenantBId
        });
        Assert.Equal(HttpStatusCode.OK, loginExistente.StatusCode);
        var sessaoExistente = (await loginExistente.Content.ReadFromJsonAsync<LoginResponse>())!;
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sessaoExistente.AccessToken);

        Assert.Equal(HttpStatusCode.NoContent,
            (await cliente.PostAsJsonAsync("/api/v1/convites-clientes/aceitar", new { token = convite.Token, senha = (string?)null })).StatusCode);
        await using var db = fixture.CriarDbContext();
        var vinculado = await db.Clientes.SingleAsync(x => x.Id == fixture.ClienteId);
        Assert.Equal(usuarioExistente.Id, vinculado.UsuarioId);
        Assert.Equal(2, await db.UsuariosTenants.IgnoreQueryFilters().CountAsync(x => x.UsuarioId == usuarioExistente.Id));
    }

    [Fact]
    public async Task Clientes_OperacoesHttpMantemIsolamentoEntreTenantsNoMySqlReal()
    {
        await using var fixture = await MySqlAuthHttpFixture.CriarAsync(incluirClientes: true);
        await using var api = await ApiProcess.IniciarAsync(fixture.ConnectionString);
        using var client = new HttpClient { BaseAddress = api.Address };
        await using var dbTenantBInicial = fixture.CriarDbContextTenantB();
        var emailOriginalClienteTenantB = await dbTenantBInicial.Clientes
            .Where(x => x.Id == fixture.ClienteTenantBId)
            .Select(x => x.Email)
            .SingleAsync();

        var loginResponse = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = fixture.Email,
            senha = fixture.Senha,
            tenantId = fixture.TenantId
        });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);

        var listResponse = await client.GetAsync("/api/v1/clientes");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var clients = await listResponse.Content.ReadFromJsonAsync<List<ClienteResponse>>();
        Assert.NotNull(clients);
        Assert.Contains(clients, x => x.Id == fixture.ClienteId);
        Assert.DoesNotContain(clients, x => x.Id == fixture.ClienteTenantBId);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/clientes/{fixture.ClienteTenantBId}")).StatusCode);

        var updateResponse = await client.PutAsJsonAsync($"/api/v1/clientes/{fixture.ClienteTenantBId}", new
        {
            nome = "Alteração indevida",
            email = "intruso@example.test"
        });
        Assert.True(updateResponse.StatusCode == HttpStatusCode.NotFound,
            $"PUT cross-tenant respondeu {(int)updateResponse.StatusCode}: {await updateResponse.Content.ReadAsStringAsync()}\n{api.ObterSaida()}");

        var statusResponse = await client.PatchAsJsonAsync($"/api/v1/clientes/{fixture.ClienteTenantBId}/status", new { ativo = false });
        Assert.Equal(HttpStatusCode.NotFound, statusResponse.StatusCode);

        await using (var dbTenantB = fixture.CriarDbContextTenantB())
        {
            var clienteTenantB = await dbTenantB.Clientes.SingleAsync(x => x.Id == fixture.ClienteTenantBId);
            Assert.Equal("Cliente B", clienteTenantB.Nome);
            Assert.Equal(emailOriginalClienteTenantB, clienteTenantB.Email);
            Assert.True(clienteTenantB.Ativo);
        }

        var createResponse = await client.PostAsJsonAsync("/api/v1/clientes", new
        {
            nome = "Criado no tenant autenticado",
            tenantId = fixture.TenantBId
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var criado = await createResponse.Content.ReadFromJsonAsync<ClienteResponse>();
        Assert.NotNull(criado);
        Assert.Equal(fixture.TenantId, criado.TenantId);

        await using var dbTenantA = fixture.CriarDbContext();
        Assert.True(await dbTenantA.Clientes.AnyAsync(x => x.Id == criado.Id && x.TenantId == fixture.TenantId));
    }

    [Fact]
    public async Task Servicos_OperacoesHttpMantemIsolamentoEPersistenciaEntreTenantsNoMySqlReal()
    {
        await using var fixture = await MySqlAuthHttpFixture.CriarAsync(incluirServicos: true);
        await using var api = await ApiProcess.IniciarAsync(fixture.ConnectionString);
        using var client = new HttpClient { BaseAddress = api.Address };

        var loginResponse = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = fixture.Email,
            senha = fixture.Senha,
            tenantId = fixture.TenantId
        });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);

        var listResponse = await client.GetAsync("/api/v1/servicos");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await listResponse.Content.ReadFromJsonAsync<List<ServicoResponse>>();
        Assert.NotNull(list);
        Assert.Contains(list, x => x.Id == fixture.ServicoId);
        Assert.DoesNotContain(list, x => x.Id == fixture.ServicoTenantBId);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/servicos/{fixture.ServicoTenantBId}")).StatusCode);

        var updateResponse = await client.PutAsJsonAsync($"/api/v1/servicos/{fixture.ServicoTenantBId}", new
        {
            nome = "Alteração indevida",
            duracaoMinutos = 90,
            preco = 999m,
            descricao = "Tentativa cross-tenant"
        });
        Assert.True(updateResponse.StatusCode == HttpStatusCode.NotFound,
            $"PUT cross-tenant respondeu {(int)updateResponse.StatusCode}: {await updateResponse.Content.ReadAsStringAsync()}\n{api.ObterSaida()}");

        var statusResponse = await client.PatchAsJsonAsync($"/api/v1/servicos/{fixture.ServicoTenantBId}/status", new { ativo = false });
        Assert.Equal(HttpStatusCode.NotFound, statusResponse.StatusCode);

        await using (var dbTenantB = fixture.CriarDbContextTenantB())
        {
            var servicoTenantB = await dbTenantB.Servicos.SingleAsync(x => x.Id == fixture.ServicoTenantBId);
            Assert.Equal("Serviço B", servicoTenantB.Nome);
            Assert.Equal("Descrição B", servicoTenantB.Descricao);
            Assert.Equal(45, servicoTenantB.DuracaoMinutos);
            Assert.Equal(75m, servicoTenantB.Preco);
            Assert.True(servicoTenantB.Ativo);
        }

        var createResponse = await client.PostAsJsonAsync("/api/v1/servicos", new
        {
            nome = "Serviço HTTP persistido",
            descricao = "Descrição enviada pela API",
            duracaoMinutos = 55,
            preco = 123.45m,
            tenantId = fixture.TenantBId
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var criado = await createResponse.Content.ReadFromJsonAsync<ServicoResponse>();
        Assert.NotNull(criado);
        Assert.Equal(fixture.TenantId, criado.TenantId);
        Assert.Equal("Serviço HTTP persistido", criado.Nome);
        Assert.Equal("Descrição enviada pela API", criado.Descricao);
        Assert.Equal(55, criado.DuracaoMinutos);
        Assert.Equal(123.45m, criado.Preco);
        Assert.True(criado.Ativo);

        var getCreatedResponse = await client.GetAsync($"/api/v1/servicos/{criado.Id}");
        Assert.Equal(HttpStatusCode.OK, getCreatedResponse.StatusCode);
        var persisted = await getCreatedResponse.Content.ReadFromJsonAsync<ServicoResponse>();
        Assert.NotNull(persisted);
        Assert.Equal(fixture.TenantId, persisted.TenantId);
        Assert.Equal("Serviço HTTP persistido", persisted.Nome);
        Assert.Equal("Descrição enviada pela API", persisted.Descricao);
        Assert.Equal(55, persisted.DuracaoMinutos);
        Assert.Equal(123.45m, persisted.Preco);
        Assert.True(persisted.Ativo);
    }

    [Fact]
    public async Task Profissionais_OperacoesHttpMantemIsolamentoEPersistenciaEntreTenantsNoMySqlReal()
    {
        await using var fixture = await MySqlAuthHttpFixture.CriarAsync(incluirProfissionais: true, incluirUnidades: true);
        await using var api = await ApiProcess.IniciarAsync(fixture.ConnectionString);
        using var client = new HttpClient { BaseAddress = api.Address };

        var loginResponse = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = fixture.Email,
            senha = fixture.Senha,
            tenantId = fixture.TenantId
        });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);

        var listResponse = await client.GetAsync("/api/v1/profissionais");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await listResponse.Content.ReadFromJsonAsync<List<ProfissionalResponse>>();
        Assert.NotNull(list);
        Assert.Contains(list, x => x.Id == fixture.ProfissionalId);
        Assert.DoesNotContain(list, x => x.Id == fixture.ProfissionalTenantBId);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/profissionais/{fixture.ProfissionalTenantBId}")).StatusCode);

        var createResponse = await client.PostAsJsonAsync("/api/v1/profissionais", new
        {
            nome = "Profissional HTTP",
            usuarioId = fixture.UsuarioId,
            tenantId = fixture.TenantBId
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var criado = await createResponse.Content.ReadFromJsonAsync<ProfissionalResponse>();
        Assert.NotNull(criado);
        Assert.Equal(fixture.TenantId, criado.TenantId);
        Assert.Equal("Profissional HTTP", criado.Nome);

        var vincularResponse = await client.PostAsync($"/api/v1/profissionais/{criado.Id}/unidades/{fixture.UnidadeId}", null);
        Assert.Equal(HttpStatusCode.Created, vincularResponse.StatusCode);
        var vinculo = await vincularResponse.Content.ReadFromJsonAsync<ProfissionalUnidadeResponse>();
        Assert.NotNull(vinculo);
        Assert.Equal(criado.Id, vinculo.ProfissionalId);
        Assert.Equal(fixture.UnidadeId, vinculo.UnidadeId);

        var listUnidadesResponse = await client.GetAsync($"/api/v1/profissionais/{criado.Id}/unidades");
        Assert.Equal(HttpStatusCode.OK, listUnidadesResponse.StatusCode);
        var unidades = await listUnidadesResponse.Content.ReadFromJsonAsync<List<ProfissionalUnidadeResponse>>();
        Assert.NotNull(unidades);
        Assert.Contains(unidades, x => x.ProfissionalId == criado.Id && x.UnidadeId == fixture.UnidadeId);

        var crossTenantLink = await client.PostAsync($"/api/v1/profissionais/{fixture.ProfissionalTenantBId}/unidades/{fixture.UnidadeId}", null);
        Assert.Equal(HttpStatusCode.NotFound, crossTenantLink.StatusCode);

        var deleteResponse = await client.DeleteAsync($"/api/v1/profissionais/{criado.Id}/unidades/{fixture.UnidadeId}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var listAfterDelete = await client.GetAsync($"/api/v1/profissionais/{criado.Id}/unidades");
        Assert.Equal(HttpStatusCode.OK, listAfterDelete.StatusCode);
        var remaining = await listAfterDelete.Content.ReadFromJsonAsync<List<ProfissionalUnidadeResponse>>();
        Assert.NotNull(remaining);
        Assert.DoesNotContain(remaining, x => x.ProfissionalId == criado.Id && x.UnidadeId == fixture.UnidadeId);
    }

    [Fact]
    public async Task Agendamentos_OperacoesHttpCalculamFimValidamConflitoEIsolamTenantsNoMySqlReal()
    {
        await using var fixture = await MySqlAgendaFixture.CriarAsync();
        await using var tenantB = await MySqlAgendaFixture.CriarAsync();

        await using var api = await ApiProcess.IniciarAsync(fixture.ConnectionString);
        using var client = new HttpClient { BaseAddress = api.Address };
        var semToken = await client.GetAsync("/api/v1/agendamentos");
        Assert.Equal(HttpStatusCode.Unauthorized, semToken.StatusCode);

        var loginResponse = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = fixture.Email,
            senha = fixture.Senha,
            tenantId = fixture.TenantId
        });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);

        var inicio = fixture.ProximoInicio;
        var criar = await client.PostAsJsonAsync("/api/v1/agendamentos", new
        {
            unidadeId = fixture.UnidadeId,
            profissionalId = fixture.ProfissionalId,
            clienteId = fixture.ClienteId,
            servicoId = fixture.ServicoId,
            inicio
        });
        Assert.True(criar.StatusCode == HttpStatusCode.Created,
            $"Criação respondeu {(int)criar.StatusCode}: {await criar.Content.ReadAsStringAsync()}");
        var agendamento = await criar.Content.ReadFromJsonAsync<AgendamentoResponse>();
        Assert.NotNull(agendamento);
        Assert.Equal(inicio.AddMinutes(fixture.DuracaoMinutos), agendamento.Fim);
        Assert.Equal(StatusAgendamento.Confirmado, agendamento.Status);

        var conflito = await client.PostAsJsonAsync("/api/v1/agendamentos", new
        {
            unidadeId = fixture.UnidadeId,
            profissionalId = fixture.ProfissionalId,
            clienteId = fixture.ClienteId,
            servicoId = fixture.ServicoId,
            inicio
        });
        Assert.Equal(HttpStatusCode.Conflict, conflito.StatusCode);

        var cancelar = await client.PatchAsync($"/api/v1/agendamentos/{agendamento.Id}/cancelar", null);
        Assert.Equal(HttpStatusCode.OK, cancelar.StatusCode);
        var cancelado = await cancelar.Content.ReadFromJsonAsync<AgendamentoResponse>();
        Assert.NotNull(cancelado);
        Assert.Equal(StatusAgendamento.Cancelado, cancelado.Status);

        var recriar = await client.PostAsJsonAsync("/api/v1/agendamentos", new
        {
            unidadeId = fixture.UnidadeId,
            profissionalId = fixture.ProfissionalId,
            clienteId = fixture.ClienteId,
            servicoId = fixture.ServicoId,
            inicio
        });
        Assert.Equal(HttpStatusCode.Created, recriar.StatusCode);
        var segundo = await recriar.Content.ReadFromJsonAsync<AgendamentoResponse>();
        Assert.NotNull(segundo);

        var concluir = await client.PatchAsync($"/api/v1/agendamentos/{segundo.Id}/concluir", null);
        Assert.Equal(HttpStatusCode.OK, concluir.StatusCode);
        var concluido = await concluir.Content.ReadFromJsonAsync<AgendamentoResponse>();
        Assert.NotNull(concluido);
        Assert.Equal(StatusAgendamento.Concluido, concluido.Status);

        var lista = await client.GetFromJsonAsync<List<AgendamentoResponse>>("/api/v1/agendamentos");
        Assert.NotNull(lista);
        var agendamentoListagem = Assert.Single(lista, x => x.Id == agendamento.Id);
        Assert.Equal("Cliente de integração", agendamentoListagem.ClienteNome);
        Assert.Equal("Profissional de integração", agendamentoListagem.ProfissionalNome);
        Assert.Equal("Serviço de integração", agendamentoListagem.ServicoNome);
        Assert.Equal("Unidade de integração", agendamentoListagem.UnidadeNome);
        Assert.Equal("UTC", agendamentoListagem.UnidadeFusoHorario);
        Assert.Contains(lista, x => x.Id == segundo.Id);

        var crossTenant = await client.PostAsJsonAsync("/api/v1/agendamentos", new
        {
            unidadeId = tenantB.UnidadeId,
            profissionalId = tenantB.ProfissionalId,
            clienteId = tenantB.ClienteId,
            servicoId = tenantB.ServicoId,
            inicio
        });
        Assert.Equal(HttpStatusCode.NotFound, crossTenant.StatusCode);

        await using var verificacao = fixture.CriarDbContext();
        Assert.Equal(2, await verificacao.Agendamentos.CountAsync());
        Assert.Contains(await verificacao.Agendamentos.ToListAsync(), x => x.Id == segundo.Id && x.Status == StatusAgendamento.Concluido);
    }

    [Fact]
    public async Task DisponibilidadeBloqueiosEIndisponibilidades_OperacoesHttpPersistemEIsolamNoMySqlReal()
    {
        await using var fixture = await MySqlAuthHttpFixture.CriarAsync(incluirProfissionais: true, incluirUnidades: true);
        await using var api = await ApiProcess.IniciarAsync(fixture.ConnectionString);
        using var client = new HttpClient { BaseAddress = api.Address };

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"/api/v1/profissionais/{fixture.ProfissionalId}/disponibilidades")).StatusCode);

        var loginResponse = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = fixture.Email,
            senha = fixture.Senha,
            tenantId = fixture.TenantId
        });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);

        var disponibilidadeResponse = await client.PutAsJsonAsync($"/api/v1/profissionais/{fixture.ProfissionalId}/disponibilidades", new[]
        {
            new { unidadeId = fixture.UnidadeId, diaSemana = 1, inicio = "08:00:00", fim = "12:00:00" },
            new { unidadeId = fixture.UnidadeId, diaSemana = 1, inicio = "13:00:00", fim = "18:00:00" }
        });
        Assert.True(disponibilidadeResponse.StatusCode == HttpStatusCode.OK,
            $"PUT de disponibilidade respondeu {(int)disponibilidadeResponse.StatusCode}: {await disponibilidadeResponse.Content.ReadAsStringAsync()}");
        var disponibilidades = await disponibilidadeResponse.Content.ReadFromJsonAsync<List<DisponibilidadeProfissionalResponse>>();
        Assert.NotNull(disponibilidades);
        Assert.Equal(2, disponibilidades.Count);

        var sobreposicaoResponse = await client.PutAsJsonAsync($"/api/v1/profissionais/{fixture.ProfissionalId}/disponibilidades", new[]
        {
            new { unidadeId = fixture.UnidadeId, diaSemana = 1, inicio = "08:00:00", fim = "13:00:00" },
            new { unidadeId = fixture.UnidadeId, diaSemana = 1, inicio = "12:30:00", fim = "18:00:00" }
        });
        Assert.Equal(HttpStatusCode.BadRequest, sobreposicaoResponse.StatusCode);

        var bloqueioResponse = await client.PostAsJsonAsync($"/api/v1/unidades/{fixture.UnidadeId}/bloqueios", new
        {
            inicio = "2026-03-02T10:00:00Z",
            fim = "2026-03-02T11:00:00Z",
            descricao = "Bloqueio HTTP"
        });
        Assert.Equal(HttpStatusCode.Created, bloqueioResponse.StatusCode);
        var bloqueio = await bloqueioResponse.Content.ReadFromJsonAsync<BloqueioAgendaResponse>();
        Assert.NotNull(bloqueio);

        var indisponibilidadeResponse = await client.PostAsJsonAsync($"/api/v1/profissionais/{fixture.ProfissionalId}/indisponibilidades", new
        {
            inicio = "2026-03-02T12:00:00Z",
            fim = "2026-03-02T14:00:00Z",
            tipo = 1,
            descricao = "Férias HTTP"
        });
        Assert.Equal(HttpStatusCode.Created, indisponibilidadeResponse.StatusCode);
        var indisponibilidade = await indisponibilidadeResponse.Content.ReadFromJsonAsync<IndisponibilidadeProfissionalResponse>();
        Assert.NotNull(indisponibilidade);

        await using (var db = fixture.CriarDbContext())
        {
            Assert.True(await db.DisponibilidadesProfissionais.AnyAsync(x => x.Id == disponibilidades[0].Id));
            Assert.True(await db.BloqueiosAgenda.AnyAsync(x => x.Id == bloqueio.Id));
            Assert.True(await db.IndisponibilidadesProfissionais.AnyAsync(x => x.Id == indisponibilidade.Id));
        }

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/profissionais/{fixture.ProfissionalTenantBId}/disponibilidades")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/unidades/{fixture.UnidadeTenantBId}/bloqueios")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/v1/unidades/{fixture.UnidadeId}/bloqueios/{bloqueio.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/v1/profissionais/{fixture.ProfissionalId}/indisponibilidades/{indisponibilidade.Id}")).StatusCode);
    }

    [Fact]
    public async Task Reserva_PersisteGrafoDaAgendaNoMySql()
    {
        await using var fixture = await MySqlAgendaFixture.CriarAsync();
        var inicio = fixture.ProximoInicio;

        await using (var db = fixture.CriarDbContext())
        {
            var reserva = new ReservaAgendamentoService(
                new TenantContext(fixture.TenantId),
                new ServicoRepository(db),
                new DisponibilidadeAgendaQuery(db),
                new AgendamentoRepository(db));

            await reserva.ReservarAsync(
                fixture.UnidadeId,
                fixture.ProfissionalId,
                fixture.ClienteId,
                fixture.ServicoId,
                inicio);
        }

        await using var verificacao = fixture.CriarDbContext();
        var agendamento = await verificacao.Agendamentos
            .Include(x => x.Unidade)
            .Include(x => x.Profissional)
            .Include(x => x.Cliente)
            .Include(x => x.Servico)
            .SingleAsync(x => x.TenantId == fixture.TenantId);

        Assert.Equal(fixture.UnidadeId, agendamento.UnidadeId);
        Assert.Equal(fixture.ProfissionalId, agendamento.ProfissionalId);
        Assert.Equal(fixture.ClienteId, agendamento.ClienteId);
        Assert.Equal(fixture.ServicoId, agendamento.ServicoId);
        Assert.Equal(inicio, agendamento.Inicio);
        Assert.Equal(inicio.AddMinutes(fixture.DuracaoMinutos), agendamento.Fim);
        Assert.Equal(fixture.UnidadeId, agendamento.Unidade!.Id);
        Assert.Equal(fixture.ProfissionalId, agendamento.Profissional!.Id);
        Assert.Equal(fixture.ClienteId, agendamento.Cliente!.Id);
        Assert.Equal(fixture.ServicoId, agendamento.Servico!.Id);

        var vinculo = await verificacao.UsuariosTenants
            .Include(x => x.Usuario)
            .SingleAsync(x => x.TenantId == fixture.TenantId && x.UsuarioId == fixture.UsuarioId);
        Assert.Equal(fixture.UsuarioId, vinculo.Usuario!.Id);
        Assert.Contains(await verificacao.ProfissionaisUnidades.ToListAsync(), x =>
            x.TenantId == fixture.TenantId &&
            x.ProfissionalId == fixture.ProfissionalId &&
            x.UnidadeId == fixture.UnidadeId);
    }

    [Fact]
    public async Task RelacionamentosTenantAware_RejeitamReferenciasDeOutroTenant()
    {
        await using var tenantA = await MySqlAgendaFixture.CriarAsync();
        await using var tenantB = await MySqlAgendaFixture.CriarAsync();

        await using (var db = tenantA.CriarDbContext())
        {
            db.ProfissionaisUnidades.Add(new ProfissionalUnidade(
                tenantA.TenantId,
                tenantA.ProfissionalId,
                tenantB.UnidadeId));

            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        await using (var db = tenantA.CriarDbContext())
        {
            db.Agendamentos.Add(new Agendamento(
                tenantA.TenantId,
                tenantA.UnidadeId,
                tenantA.ProfissionalId,
                tenantA.ClienteId,
                tenantB.ServicoId,
                tenantA.ProximoInicio,
                tenantA.ProximoInicio.AddMinutes(tenantA.DuracaoMinutos)));

            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
    }

    [Fact]
    public async Task FiltroGlobal_IsolaEntidadesPeloTenantAtual()
    {
        await using var tenantA = await MySqlAgendaFixture.CriarAsync();
        await using var tenantB = await MySqlAgendaFixture.CriarAsync();

        await using (var dbA = tenantA.CriarDbContext())
        {
            Assert.True(await dbA.Clientes.AnyAsync(x => x.Id == tenantA.ClienteId));
            Assert.False(await dbA.Clientes.AnyAsync(x => x.Id == tenantB.ClienteId));
        }

        await using var dbB = tenantB.CriarDbContext();
        Assert.True(await dbB.Clientes.AnyAsync(x => x.Id == tenantB.ClienteId));
    }

    private sealed class MySqlAuthHttpFixture : IAsyncDisposable
    {
        private readonly DbContextOptions<AgendaEDbContext> _options;
        private readonly DbContextOptions<AgendaEDbContext> _optionsTenantB;
        private bool _seededTenantA;
        private bool _seededTenantB;

        private MySqlAuthHttpFixture(bool incluirClientes, bool incluirServicos, bool incluirProfissionais = false, bool incluirUnidades = false)
        {
            Email = $"http-{Guid.NewGuid():N}@agendae.test";
            Senha = $"Senha-{Guid.NewGuid():N}!";
            var (proximoInicio, diaSemana) = ObterProximoInicio();
            ProximoInicio = proximoInicio;
            DiaSemanaDisponivel = diaSemana;
            var tenant = new Tenant("Tenant de login HTTP", $"http-{Guid.NewGuid():N}", TipoNegocio.SalaoBeleza, "UTC");
            var usuario = new Usuario(Email, "Usuário HTTP");
            TenantId = tenant.Id;
            UsuarioId = usuario.Id;
            typeof(Usuario).GetProperty(nameof(Usuario.SenhaHash))!
                .SetValue(usuario, new BcryptHashSenha().Gerar(Senha));
            var vinculo = new UsuarioTenant(tenant.Id, usuario.Id, PerfilSistema.Proprietario);
            var dadosTenantA = new List<object> { tenant, usuario, vinculo };
            var dadosTenantB = new List<object>();
            if (incluirServicos)
            {
                var servico = new Servico(tenant.Id, "Serviço A", 30, 50m, "Descrição A");
                ServicoId = servico.Id;
                dadosTenantA.Add(servico);
            }
            else
            {
                ServicoId = Guid.Empty;
                ServicoTenantBId = Guid.Empty;
            }

            if (incluirClientes)
            {
                ClienteEmail = $"client-{Guid.NewGuid():N}@agendae.test";
                var cliente = new Cliente(tenant.Id, "Cliente A", ClienteEmail);
                ClienteId = cliente.Id;
                dadosTenantA.Add(cliente);
            }
            else
            {
                ClienteId = Guid.Empty;
                ClienteEmail = string.Empty;
                ClienteTenantBId = Guid.Empty;
            }

            if (incluirProfissionais)
            {
                var profissional = new Profissional(tenant.Id, "Profissional A", usuario.Id);
                ProfissionalId = profissional.Id;
                dadosTenantA.Add(profissional);
                if (incluirUnidades)
                {
                    var estabelecimento = new Estabelecimento(tenant.Id, "Estabelecimento HTTP", $"http-estab-{Guid.NewGuid():N}");
                    var unidade = new Unidade(tenant.Id, estabelecimento.Id, "Unidade A", "UTC");
                    UnidadeId = unidade.Id;
                    dadosTenantA.Add(estabelecimento);
                    dadosTenantA.Add(unidade);
                    dadosTenantA.Add(new ProfissionalUnidade(tenant.Id, profissional.Id, unidade.Id));
                    dadosTenantA.Add(new HorarioFuncionamentoUnidade(tenant.Id, unidade.Id, diaSemana, new TimeOnly(8, 0), new TimeOnly(18, 0)));
                    dadosTenantA.Add(new DisponibilidadeProfissional(tenant.Id, profissional.Id, unidade.Id, diaSemana, new TimeOnly(8, 0), new TimeOnly(18, 0)));
                }
            }
            else
            {
                ProfissionalId = Guid.Empty;
                ProfissionalTenantBId = Guid.Empty;
                UnidadeId = Guid.Empty;
            }

            if (incluirClientes || incluirServicos || incluirProfissionais)
            {
                var tenantB = new Tenant("Tenant B de integração", $"http-b-{Guid.NewGuid():N}", TipoNegocio.SalaoBeleza, "UTC");
                EmailTenantB = $"http-b-{Guid.NewGuid():N}@agendae.test";
                SenhaTenantB = $"Senha-{Guid.NewGuid():N}!";
                var usuarioB = new Usuario(EmailTenantB, "Usuário B");
                typeof(Usuario).GetProperty(nameof(Usuario.SenhaHash))!
                    .SetValue(usuarioB, new BcryptHashSenha().Gerar(SenhaTenantB));
                var usuarioTenantB = new UsuarioTenant(tenantB.Id, usuarioB.Id, PerfilSistema.Proprietario);
                TenantBId = tenantB.Id;
                UsuarioTenantBId = usuarioB.Id;
                dadosTenantB.AddRange([tenantB, usuarioB, usuarioTenantB]);
                if (incluirClientes)
                {
                    var clienteB = new Cliente(tenantB.Id, "Cliente B", $"client-b-{Guid.NewGuid():N}@agendae.test");
                    ClienteTenantBId = clienteB.Id;
                    dadosTenantB.Add(clienteB);
                }
                if (incluirServicos)
                {
                    var servicoB = new Servico(tenantB.Id, "Serviço B", 45, 75m, "Descrição B");
                    ServicoTenantBId = servicoB.Id;
                    dadosTenantB.Add(servicoB);
                }
                if (incluirProfissionais)
                {
                    var profissionalB = new Profissional(tenantB.Id, "Profissional B", usuarioB.Id);
                    ProfissionalTenantBId = profissionalB.Id;
                    dadosTenantB.Add(profissionalB);
                    if (incluirUnidades)
                    {
                        var estabelecimentoB = new Estabelecimento(tenantB.Id, "Estabelecimento B", $"http-estab-b-{Guid.NewGuid():N}");
                        var unidadeB = new Unidade(tenantB.Id, estabelecimentoB.Id, "Unidade B", "UTC");
                        UnidadeTenantBId = unidadeB.Id;
                        dadosTenantB.Add(estabelecimentoB);
                        dadosTenantB.Add(unidadeB);
                    }
                }
            }
            else
            {
                TenantBId = Guid.Empty;
                UsuarioTenantBId = Guid.Empty;
                EmailTenantB = string.Empty;
                SenhaTenantB = string.Empty;
            }
            DadosIniciais = dadosTenantA;
            DadosIniciaisTenantB = dadosTenantB;

            ConnectionString = ObterConnectionString();
            _options = new DbContextOptionsBuilder<AgendaEDbContext>().UseMySQL(ConnectionString).Options;
            _optionsTenantB = new DbContextOptionsBuilder<AgendaEDbContext>().UseMySQL(ConnectionString).Options;
        }

        public Guid TenantId { get; }
        public Guid UsuarioId { get; }
        public Guid ClienteId { get; }
        public string ClienteEmail { get; }
        public Guid TenantBId { get; }
        public Guid UsuarioTenantBId { get; }
        public Guid ClienteTenantBId { get; }
        public Guid ServicoId { get; }
        public Guid ServicoTenantBId { get; }
        public Guid ProfissionalId { get; }
        public Guid ProfissionalTenantBId { get; }
        public Guid UnidadeId { get; }
        public Guid UnidadeTenantBId { get; }
        public string Email { get; }
        public string Senha { get; }
        public string EmailTenantB { get; }
        public string SenhaTenantB { get; }
        public DateTimeOffset ProximoInicio { get; }
        public DayOfWeek DiaSemanaDisponivel { get; }
        public string ConnectionString { get; }
        private List<Guid> UsuariosExtras { get; } = [];
        private List<object> DadosIniciais { get; }
        private List<object> DadosIniciaisTenantB { get; }

        public static async Task<MySqlAuthHttpFixture> CriarAsync(bool incluirClientes = false, bool incluirServicos = false, bool incluirProfissionais = false, bool incluirUnidades = false)
        {
            var fixture = new MySqlAuthHttpFixture(incluirClientes, incluirServicos, incluirProfissionais, incluirUnidades);
            try
            {
                await using var db = fixture.CriarDbContext();
                await db.Database.OpenConnectionAsync();
                await using var command = db.Database.GetDbConnection().CreateCommand();
                command.CommandText = "SELECT VERSION()";
                var version = Convert.ToString(await command.ExecuteScalarAsync());
                if (version is null || !version.StartsWith("8.0.", StringComparison.Ordinal))
                    throw new InvalidOperationException("O teste HTTP exige MySQL 8.0 local.");
                var migrations = await db.Database.GetAppliedMigrationsAsync();
                if (!migrations.Any(x => x.EndsWith("_CriacaoInicial", StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidOperationException("O banco de integração ainda não tem CriacaoInicial aplicada.");
                if (!migrations.Any(x => x.EndsWith("_PersistenciaRefreshTokens", StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidOperationException("O banco de integração ainda não tem PersistenciaRefreshTokens aplicada. Aplique a migration manualmente antes dos testes MySQL de autenticação.");
                if (incluirClientes && !migrations.Any(x => x.EndsWith("_ConvitesCliente", StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidOperationException("O banco de integração ainda não tem ConvitesCliente aplicada. Aplique a migration manualmente antes dos testes MySQL de clientes.");
                if (!migrations.Any(x => x.EndsWith("_ConfiguracaoIntervaloAgendamentoTenant", StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidOperationException("O banco de integração ainda não tem ConfiguracaoIntervaloAgendamentoTenant aplicada. Aplique a migration manualmente antes dos testes MySQL de agenda self-service.");

                db.AddRange(fixture.DadosIniciais);
                await db.SaveChangesAsync();
                fixture._seededTenantA = true;

                if (incluirClientes || incluirServicos || incluirProfissionais)
                {
                    await using var dbTenantB = fixture.CriarDbContextTenantB();
                    dbTenantB.AddRange(fixture.DadosIniciaisTenantB);
                    await dbTenantB.SaveChangesAsync();
                    fixture._seededTenantB = true;
                }
                return fixture;
            }
            catch
            {
                await fixture.DisposeAsync();
                throw;
            }
        }

        public AgendaEDbContext CriarDbContext() => new(_options, new TenantContext(TenantId));
        public AgendaEDbContext CriarDbContextTenantB() => new(_optionsTenantB, new TenantContext(TenantBId));
        public void RegistrarUsuarioExtra(Guid usuarioId) => UsuariosExtras.Add(usuarioId);

        private static (DateTimeOffset Inicio, DayOfWeek DiaSemana) ObterProximoInicio()
        {
            var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
            var diasAteSegunda = ((int)DayOfWeek.Monday - (int)hoje.DayOfWeek + 7) % 7;
            if (diasAteSegunda == 0)
                diasAteSegunda = 7;

            var data = hoje.AddDays(diasAteSegunda);
            var inicio = new DateTimeOffset(data.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc));
            return (inicio, data.DayOfWeek);
        }

        public async ValueTask DisposeAsync()
        {
            if (!_seededTenantA && !_seededTenantB)
                return;

            if (_seededTenantB)
            {
                await using var dbTenantB = CriarDbContextTenantB();
                await dbTenantB.Agendamentos.IgnoreQueryFilters().Where(x => x.TenantId == TenantBId).ExecuteDeleteAsync();
                await dbTenantB.RefreshTokens.IgnoreQueryFilters().Where(x => x.TenantId == TenantBId).ExecuteDeleteAsync();
                await dbTenantB.DisponibilidadesProfissionais.IgnoreQueryFilters().Where(x => x.TenantId == TenantBId).ExecuteDeleteAsync();
                await dbTenantB.BloqueiosAgenda.IgnoreQueryFilters().Where(x => x.TenantId == TenantBId).ExecuteDeleteAsync();
                await dbTenantB.IndisponibilidadesProfissionais.IgnoreQueryFilters().Where(x => x.TenantId == TenantBId).ExecuteDeleteAsync();
                await dbTenantB.HorariosFuncionamentoUnidade.IgnoreQueryFilters().Where(x => x.TenantId == TenantBId).ExecuteDeleteAsync();
                await dbTenantB.ConvitesClientes.IgnoreQueryFilters().Where(x => x.TenantId == TenantBId).ExecuteDeleteAsync();
                await dbTenantB.Clientes.IgnoreQueryFilters().Where(x => x.TenantId == TenantBId).ExecuteDeleteAsync();
                await dbTenantB.Servicos.IgnoreQueryFilters().Where(x => x.TenantId == TenantBId).ExecuteDeleteAsync();
                await dbTenantB.ProfissionaisUnidades.IgnoreQueryFilters().Where(x => x.TenantId == TenantBId).ExecuteDeleteAsync();
                await dbTenantB.Profissionais.IgnoreQueryFilters().Where(x => x.TenantId == TenantBId).ExecuteDeleteAsync();
                await dbTenantB.Unidades.IgnoreQueryFilters().Where(x => x.TenantId == TenantBId).ExecuteDeleteAsync();
                await dbTenantB.Estabelecimentos.IgnoreQueryFilters().Where(x => x.TenantId == TenantBId).ExecuteDeleteAsync();
                await dbTenantB.UsuariosTenants.IgnoreQueryFilters().Where(x => x.TenantId == TenantBId).ExecuteDeleteAsync();
                await dbTenantB.Usuarios.Where(x => x.Id == UsuarioTenantBId).ExecuteDeleteAsync();
                await dbTenantB.Tenants.Where(x => x.Id == TenantBId).ExecuteDeleteAsync();
                _seededTenantB = false;
            }

            if (_seededTenantA)
            {
                await using var db = CriarDbContext();
                await db.Agendamentos.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
                await db.DisponibilidadesProfissionais.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
                await db.BloqueiosAgenda.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
                await db.IndisponibilidadesProfissionais.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
                await db.HorariosFuncionamentoUnidade.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
                await db.ConvitesClientes.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
                await db.Clientes.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
                await db.Servicos.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
                await db.ProfissionaisUnidades.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
                await db.Profissionais.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
                await db.Unidades.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
                await db.Estabelecimentos.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
                await db.RefreshTokens.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
                await db.UsuariosTenants.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
                await db.Usuarios.Where(x => x.Id == UsuarioId).ExecuteDeleteAsync();
                await db.Usuarios.Where(x => UsuariosExtras.Contains(x.Id)).ExecuteDeleteAsync();
                await db.Tenants.Where(x => x.Id == TenantId).ExecuteDeleteAsync();
                _seededTenantA = false;
            }
        }
    }

    private sealed class ApiProcess : IAsyncDisposable
    {
        private readonly Process _process;
        private readonly System.Text.StringBuilder _output = new();

        private ApiProcess(Process process, Uri address)
        {
            _process = process;
            Address = address;
            _process.OutputDataReceived += (_, args) => { if (args.Data is not null) lock (_output) _output.AppendLine(args.Data); };
            _process.ErrorDataReceived += (_, args) => { if (args.Data is not null) lock (_output) _output.AppendLine(args.Data); };
            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();
        }

        public Uri Address { get; }

        public static async Task<ApiProcess> IniciarAsync(string connectionString)
        {
            var portListener = new TcpListener(IPAddress.Loopback, 0);
            portListener.Start();
            var port = ((IPEndPoint)portListener.LocalEndpoint).Port;
            portListener.Stop();

            var root = LocalizarRaizRepositorio();
            var project = Path.Combine(root, "src", "AgendaE.Api", "AgendaE.Api.csproj");
            var address = new Uri($"http://127.0.0.1:{port}");
            var start = new ProcessStartInfo("dotnet")
            {
                WorkingDirectory = root,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            start.ArgumentList.Add("run");
            start.ArgumentList.Add("--no-build");
            start.ArgumentList.Add("--no-launch-profile");
            start.ArgumentList.Add("--project");
            start.ArgumentList.Add(project);
            // Integration tests must never apply pending migrations through the API development seeder.
            start.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
            start.Environment["ASPNETCORE_URLS"] = address.ToString();
            start.Environment["ConnectionStrings__AgendaE"] = connectionString;
            start.Environment["Authentication__Jwt__Key"] = "agendae-integration-test-signing-key-at-least-32-bytes";
            start.Environment["Authentication__Jwt__Issuer"] = "AgendaE";
            start.Environment["Authentication__Jwt__Audience"] = "AgendaE";
            start.Environment["Authentication__Jwt__AccessTokenMinutes"] = "5";
            start.Environment["Logging__EventLog__LogLevel__Default"] = "None";

            var process = Process.Start(start) ?? throw new InvalidOperationException("Não foi possível iniciar a API para o teste HTTP.");
            var api = new ApiProcess(process, address);
            using var client = new HttpClient { BaseAddress = address, Timeout = TimeSpan.FromSeconds(2) };
            var deadline = DateTimeOffset.UtcNow.AddSeconds(30);
            while (DateTimeOffset.UtcNow < deadline)
            {
                if (process.HasExited)
                    throw new InvalidOperationException($"A API terminou antes de iniciar. {api.ObterSaida()}");

                try
                {
                    using var response = await client.GetAsync("/health");
                    if (response.IsSuccessStatusCode)
                        return api;
                }
                catch (HttpRequestException) { }
                catch (TaskCanceledException) { }

                await Task.Delay(250);
            }

            await api.DisposeAsync();
            throw new TimeoutException($"A API não iniciou no prazo do teste HTTP. {api.ObterSaida()}");
        }

        public string ObterSaida()
        {
            lock (_output) return _output.ToString();
        }

        private static string LocalizarRaizRepositorio()
        {
            for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
                if (File.Exists(Path.Combine(directory.FullName, "AgendaE.sln")))
                    return directory.FullName;

            throw new DirectoryNotFoundException("Não foi possível localizar a raiz do projeto AgendaE para o teste HTTP.");
        }

        public async ValueTask DisposeAsync()
        {
            if (!_process.HasExited)
                _process.Kill(entireProcessTree: true);
            await _process.WaitForExitAsync();
            _process.Dispose();
        }
    }

    private static string ObterConnectionString()
    {
        var connectionString = Environment.GetEnvironmentVariable("AGENDAE_TEST_CONNECTION_STRING")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__AgendaE")
            ?? LerAppSettings("appsettings.Development.json")
            ?? LerAppSettings("appsettings.json");

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "Configure AGENDAE_TEST_CONNECTION_STRING, ConnectionStrings__AgendaE ou ConnectionStrings:AgendaE nos appsettings para executar os testes MySQL.");

        var settings = new MySqlConnectionStringBuilder(connectionString);
        if (settings.Password.Equals("SUA_SENHA", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Substitua a senha placeholder da connection string antes de executar os testes MySQL.");
        if (!settings.Server.Equals("localhost", StringComparison.OrdinalIgnoreCase) &&
            settings.Server != "127.0.0.1" && settings.Server != "::1")
            throw new InvalidOperationException("Os testes de integração aceitam somente um servidor MySQL local.");
        if (!settings.Database.Equals("agendae_testes", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Os testes de integração foram configurados para o banco local agendae_testes.");

        settings.SslMode = MySqlSslMode.Disabled;
        settings.AllowPublicKeyRetrieval = true;
        return settings.ConnectionString;
    }

    private static string? LerAppSettings(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, fileName);
        if (!File.Exists(path))
            return null;

        using var document = JsonDocument.Parse(File.ReadAllText(path));
        if (!document.RootElement.TryGetProperty("ConnectionStrings", out var section) ||
            !section.TryGetProperty("AgendaE", out var value) ||
            value.ValueKind != JsonValueKind.String)
            return null;

        return value.GetString();
    }

    private sealed class MySqlAgendaFixture : IAsyncDisposable
    {
        private readonly DbContextOptions<AgendaEDbContext> _options;
        private bool _seeded;

        private MySqlAgendaFixture()
        {
            var tenant = new Tenant("Tenant de integração", $"it-{Guid.NewGuid():N}", TipoNegocio.SalaoBeleza, "UTC");
            Email = $"it-{Guid.NewGuid():N}@agendae.test";
            Senha = $"Senha-{Guid.NewGuid():N}!";
            var usuario = new Usuario(Email, "Usuário de integração");
            typeof(Usuario).GetProperty(nameof(Usuario.SenhaHash))!
                .SetValue(usuario, new BcryptHashSenha().Gerar(Senha));
            var estabelecimento = new Estabelecimento(tenant.Id, "Estabelecimento de integração", $"it-{Guid.NewGuid():N}");
            var unidade = new Unidade(tenant.Id, estabelecimento.Id, "Unidade de integração", "UTC");
            var vinculo = new UsuarioTenant(tenant.Id, usuario.Id, PerfilSistema.Proprietario);
            var profissional = new Profissional(tenant.Id, "Profissional de integração", usuario.Id);
            var cliente = new Cliente(tenant.Id, "Cliente de integração");
            var servico = new Servico(tenant.Id, "Serviço de integração", 60, 75m);
            var profissionalUnidade = new ProfissionalUnidade(tenant.Id, profissional.Id, unidade.Id);
            var (inicio, diaSemana) = ObterProximoInicio();

            TenantId = tenant.Id;
            UsuarioId = usuario.Id;
            EstabelecimentoId = estabelecimento.Id;
            UnidadeId = unidade.Id;
            VinculoId = vinculo.Id;
            ProfissionalId = profissional.Id;
            ClienteId = cliente.Id;
            ServicoId = servico.Id;
            ProfissionalUnidadeId = profissionalUnidade.Id;
            ProximoInicio = inicio;
            DuracaoMinutos = servico.DuracaoMinutos;

            var connectionString = ObterConnectionString();
            ConnectionString = connectionString;
            _options = new DbContextOptionsBuilder<AgendaEDbContext>()
                .UseMySQL(connectionString)
                .Options;

            DadosIniciais =
            [
                tenant,
                usuario,
                estabelecimento,
                unidade,
                vinculo,
                profissional,
                cliente,
                servico,
                profissionalUnidade,
                new HorarioFuncionamentoUnidade(tenant.Id, unidade.Id, diaSemana, new TimeOnly(8, 0), new TimeOnly(18, 0)),
                new DisponibilidadeProfissional(tenant.Id, profissional.Id, unidade.Id, diaSemana, new TimeOnly(8, 0), new TimeOnly(18, 0))
            ];
        }

        private List<object> DadosIniciais { get; }
        public Guid TenantId { get; }
        public string Email { get; }
        public string Senha { get; }
        public string ConnectionString { get; }
        public Guid UsuarioId { get; }
        public Guid EstabelecimentoId { get; }
        public Guid UnidadeId { get; }
        public Guid VinculoId { get; }
        public Guid ProfissionalId { get; }
        public Guid ClienteId { get; }
        public Guid ServicoId { get; }
        public Guid ProfissionalUnidadeId { get; }
        public DateTimeOffset ProximoInicio { get; }
        public int DuracaoMinutos { get; }

        public static async Task<MySqlAgendaFixture> CriarAsync()
        {
            var fixture = new MySqlAgendaFixture();
            try
            {
                await fixture.ValidarBancoAsync();
                await using var db = fixture.CriarDbContext();
                db.AddRange(fixture.DadosIniciais);
                await db.SaveChangesAsync();
                fixture._seeded = true;
                return fixture;
            }
            catch
            {
                await fixture.DisposeAsync();
                throw;
            }
        }

        public AgendaEDbContext CriarDbContext() =>
            new(_options, new TenantContext(TenantId));

        private async Task ValidarBancoAsync()
        {
            await using var db = CriarDbContext();
            await db.RefreshTokens.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
            var connection = db.Database.GetDbConnection();
            try
            {
                await connection.OpenAsync();
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    $"Não foi possível conectar ao MySQL local de integração: {exception.Message}", exception);
            }

            await using (var command = connection.CreateCommand())
            {
                command.CommandText = "SELECT VERSION()";
                var version = Convert.ToString(await command.ExecuteScalarAsync());
                if (version is null || !version.StartsWith("8.0.", StringComparison.Ordinal))
                    throw new InvalidOperationException("Os testes de integração exigem MySQL 8.0 local.");
            }

            var migrations = await db.Database.GetAppliedMigrationsAsync();
            if (!migrations.Any(x => x.EndsWith("_CriacaoInicial", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("O banco de integração ainda não tem CriacaoInicial aplicada.");
            if (!migrations.Any(x => x.EndsWith("_PersistenciaRefreshTokens", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("O banco de integração ainda não tem PersistenciaRefreshTokens aplicada. Aplique a migration manualmente antes dos testes MySQL de autenticação.");
        }

        private static string ObterConnectionString()
        {
            var connectionString = Environment.GetEnvironmentVariable("AGENDAE_TEST_CONNECTION_STRING")
                ?? Environment.GetEnvironmentVariable("ConnectionStrings__AgendaE")
                ?? LerAppSettings("appsettings.Development.json")
                ?? LerAppSettings("appsettings.json");

            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException(
                    "Configure AGENDAE_TEST_CONNECTION_STRING, ConnectionStrings__AgendaE ou ConnectionStrings:AgendaE nos appsettings para executar os testes MySQL.");

            var settings = new MySqlConnectionStringBuilder(connectionString);
            if (settings.Password.Equals("SUA_SENHA", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Substitua a senha placeholder da connection string antes de executar os testes MySQL.");
            if (!settings.Server.Equals("localhost", StringComparison.OrdinalIgnoreCase) &&
                settings.Server != "127.0.0.1" && settings.Server != "::1")
                throw new InvalidOperationException("Os testes de integração aceitam somente um servidor MySQL local.");
            if (!settings.Database.Equals("agendae_testes", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Os testes de integração foram configurados para o banco local agendae_testes.");

            settings.SslMode = MySqlSslMode.Disabled;
            settings.AllowPublicKeyRetrieval = true;
            return settings.ConnectionString;
        }

        private static string? LerAppSettings(string fileName)
        {
            var path = Path.Combine(AppContext.BaseDirectory, fileName);
            if (!File.Exists(path))
                return null;

            using var document = JsonDocument.Parse(File.ReadAllText(path));
            if (!document.RootElement.TryGetProperty("ConnectionStrings", out var section) ||
                !section.TryGetProperty("AgendaE", out var value) ||
                value.ValueKind != JsonValueKind.String)
                return null;

            return value.GetString();
        }

        private static (DateTimeOffset Inicio, DayOfWeek DiaSemana) ObterProximoInicio()
        {
            var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
            var diasAteSegunda = ((int)DayOfWeek.Monday - (int)hoje.DayOfWeek + 7) % 7;
            if (diasAteSegunda == 0)
                diasAteSegunda = 7;

            var data = hoje.AddDays(diasAteSegunda);
            var inicio = new DateTimeOffset(data.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc));
            return (inicio, data.DayOfWeek);
        }

        public async ValueTask DisposeAsync()
        {
            if (!_seeded)
                return;

            await using var db = CriarDbContext();
            await db.Agendamentos.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
            await db.BloqueiosAgenda.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
            await db.DisponibilidadesProfissionais.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
            await db.ExcecoesHorarioUnidade.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
            await db.HorariosFuncionamentoUnidade.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
            await db.IndisponibilidadesProfissionais.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
            await db.ModulosEstabelecimentos.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
            await db.ModulosTenants.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
            await db.ProfissionaisUnidades.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
            await db.Profissionais.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
            await db.RefreshTokens.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
            await db.UsuariosTenants.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
            await db.Clientes.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
            await db.Servicos.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
            await db.Unidades.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
            await db.Estabelecimentos.IgnoreQueryFilters().Where(x => x.TenantId == TenantId).ExecuteDeleteAsync();
            await db.Usuarios.Where(x => x.Id == UsuarioId).ExecuteDeleteAsync();
            await db.Tenants.Where(x => x.Id == TenantId).ExecuteDeleteAsync();
            _seeded = false;
        }
    }

    private sealed class TenantContext(Guid tenantId) : ITenantContext
    {
        public Guid? TenantId => tenantId;
        public Guid? UsuarioId => null;
        public Guid? UnidadeId => null;
        public bool EstaAutenticado => true;
    }
}
