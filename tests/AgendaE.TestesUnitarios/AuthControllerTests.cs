using AgendaE.Api.Controllers;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaE.TestesUnitarios;

public sealed class AuthControllerTests
{
    private static readonly Guid TenantId = Guid.NewGuid();

    [Fact]
    public async Task LoginValido_Retorna200ComTokensDoServico()
    {
        var expiraEm = DateTimeOffset.UtcNow.AddMinutes(15);
        var service = new AuthenticationServiceFake(new(true, "access", "refresh", expiraEm));
        var controller = new AuthController(service, new TenantContextFake());

        var result = await controller.Login(Request(), CancellationToken.None);

        var response = Assert.IsType<LoginResponse>(Assert.IsType<OkObjectResult>(result).Value);
        Assert.Equal("access", response.AccessToken);
        Assert.Equal("refresh", response.RefreshToken);
        Assert.Equal(expiraEm, response.ExpiraEm);
        Assert.Equal(("usuario@exemplo.com", "senha", TenantId), service.ReceivedArguments);
    }

    [Fact]
    public async Task RefreshValido_RetornaNovoParDeTokens()
    {
        var expiraEm = DateTimeOffset.UtcNow.AddMinutes(15);
        var service = new AuthenticationServiceFake(new(true, "access-novo", "refresh-novo", expiraEm));
        var controller = new AuthController(service, new TenantContextFake());

        var result = await controller.Refresh(new RefreshTokenRequest { RefreshToken = "refresh-anterior-com-tamanho-valido-123456" }, CancellationToken.None);

        var response = Assert.IsType<LoginResponse>(Assert.IsType<OkObjectResult>(result).Value);
        Assert.Equal("access-novo", response.AccessToken);
        Assert.Equal("refresh-novo", response.RefreshToken);
        Assert.Equal(expiraEm, response.ExpiraEm);
        Assert.Equal("refresh-anterior-com-tamanho-valido-123456", service.ReceivedRefreshToken);
    }

    [Fact]
    public async Task RevokeValido_Retorna204()
    {
        var service = new AuthenticationServiceFake(new(false));
        var controller = new AuthController(service, new TenantContextFake());

        var result = await controller.Revoke(new RefreshTokenRequest { RefreshToken = "refresh-token-valido-12345678901234567890" }, CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal("refresh-token-valido-12345678901234567890", service.ReceivedRefreshToken);
    }

    [Fact]
    public async Task CredenciaisInvalidas_Retornam401ComMensagemGenerica()
    {
        var service = new AuthenticationServiceFake(new(false));
        var controller = new AuthController(service, new TenantContextFake());

        var result = Assert.IsType<UnauthorizedObjectResult>(await controller.Login(Request(), CancellationToken.None));

        Assert.Equal(401, Assert.IsType<ProblemDetails>(result.Value).Status);
        Assert.DoesNotContain("tenant", Assert.IsType<ProblemDetails>(result.Value).Detail!, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("senha incorreta", Assert.IsType<ProblemDetails>(result.Value).Detail!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RequestInvalido_Retorna400()
    {
        var controller = new AuthController(new AuthenticationServiceFake(new(false)), new TenantContextFake());
        controller.ModelState.AddModelError(nameof(LoginRequest.Email), "Email inválido.");

        var result = await controller.Login(Request(), CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task Me_RetornaIdentidadeDoRepositorioAssociadaAoContextoAutenticado()
    {
        var usuarioId = Guid.NewGuid();
        var unidadeId = Guid.NewGuid();
        var context = new TenantContextFake(usuarioId, TenantId, unidadeId, true);
        var service = new AuthenticationServiceFake(new(false), new("Tauan Teste", "Barbearia Teste", TipoNegocio.Barbearia));
        var controller = new AuthController(service, context);

        var result = Assert.IsType<OkObjectResult>(await controller.Me(CancellationToken.None));
        var response = Assert.IsType<AuthContextResponse>(result.Value);

        Assert.Equal(usuarioId, response.UsuarioId);
        Assert.Equal(TenantId, response.TenantId);
        Assert.Equal(unidadeId, response.UnidadeId);
        Assert.True(response.Autenticado);
        Assert.Equal("Tauan Teste", response.NomeUsuario);
        Assert.Equal("Barbearia Teste", response.NomeTenant);
        Assert.Equal(nameof(TipoNegocio.Barbearia), response.TipoNegocio);
        Assert.Equal((usuarioId, TenantId), service.ReceivedIdentityIds);
    }

    [Fact]
    public async Task Me_Retorna401QuandoContextoNaoPossuiIdentidadeAutenticada()
    {
        var context = new TenantContextFake(null, TenantId, null, true);
        var controller = new AuthController(new AuthenticationServiceFake(new(false)), context);

        Assert.IsType<UnauthorizedResult>(await controller.Me(CancellationToken.None));
    }

    [Fact]
    public void EndpointLogin_EPublicoENaoExigeAutenticacao()
    {
        var method = typeof(AuthController).GetMethod(nameof(AuthController.Login))!;

        Assert.NotNull(typeof(AuthController).GetCustomAttributes(typeof(ApiControllerAttribute), true).SingleOrDefault());
        Assert.NotNull(method.GetCustomAttributes(typeof(AllowAnonymousAttribute), true).SingleOrDefault());
        Assert.Empty(method.GetCustomAttributes(typeof(AuthorizeAttribute), true));
    }

    [Fact]
    public void LoginRequest_RejeitaTenantIdVazio()
    {
        var request = new LoginRequest { Email = "usuario@exemplo.com", Senha = "senha", TenantId = Guid.Empty };
        var results = new List<System.ComponentModel.DataAnnotations.ValidationResult>();

        var valid = System.ComponentModel.DataAnnotations.Validator.TryValidateObject(
            request,
            new System.ComponentModel.DataAnnotations.ValidationContext(request),
            results,
            validateAllProperties: true);

        Assert.False(valid);
        Assert.Contains(results, result => result.MemberNames.Contains(nameof(LoginRequest.TenantId)));
    }

    private static LoginRequest Request() => new()
    {
        Email = "usuario@exemplo.com",
        Senha = "senha",
        TenantId = TenantId
    };

    private sealed class AuthenticationServiceFake(
        ResultadoAutenticacao result,
        DadosIdentidadeAutenticada? identidade = null) : IAuthenticationService
    {
        public (string Email, string Senha, Guid TenantId)? ReceivedArguments { get; private set; }
        public string? ReceivedRefreshToken { get; private set; }
        public (Guid UsuarioId, Guid TenantId)? ReceivedIdentityIds { get; private set; }

        public Task<DadosIdentidadeAutenticada?> ObterIdentidadeAsync(Guid usuarioId, Guid tenantId, CancellationToken cancellationToken = default)
        {
            ReceivedIdentityIds = (usuarioId, tenantId);
            return Task.FromResult(identidade);
        }

        public Task<ResultadoAutenticacao> AutenticarAsync(string email, string senha, Guid tenantId, CancellationToken cancellationToken = default)
        {
            ReceivedArguments = (email, senha, tenantId);
            return Task.FromResult(result);
        }

        public Task<ResultadoAutenticacao> RenovarAsync(string refreshToken, CancellationToken cancellationToken = default)
        {
            ReceivedRefreshToken = refreshToken;
            return Task.FromResult(result);
        }

        public Task<bool> RevogarAsync(string refreshToken, CancellationToken cancellationToken = default)
        {
            ReceivedRefreshToken = refreshToken;
            return Task.FromResult(true);
        }
    }

    private sealed class TenantContextFake(
        Guid? usuarioId = null,
        Guid? tenantId = null,
        Guid? unidadeId = null,
        bool estaAutenticado = false) : ITenantContext
    {
        public Guid? UsuarioId => usuarioId;
        public Guid? TenantId => tenantId;
        public Guid? UnidadeId => unidadeId;
        public bool EstaAutenticado => estaAutenticado;
    }
}
