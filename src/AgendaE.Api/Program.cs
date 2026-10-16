using System.Security.Claims;
using System.Text;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Aplicacao.Servicos;
using AgendaE.Infraestrutura.Persistencia;
using AgendaE.Infraestrutura.Seguranca;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantContext, TenantContextHttp>();
builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
builder.Services.AddScoped<IClienteService, ClienteService>();
builder.Services.AddScoped<IConviteClienteService, ConviteClienteService>();
builder.Services.AddScoped<IServicoService, ServicoService>();
builder.Services.AddScoped<IProfissionalService, ProfissionalService>();
builder.Services.AddScoped<IUnidadeService, UnidadeService>();
builder.Services.AddScoped<IDisponibilidadeProfissionalService, DisponibilidadeProfissionalService>();
builder.Services.AddScoped<IAgendamentoService, AgendamentoService>();
builder.Services.AddScoped<IAgendaClienteService, AgendaClienteService>();
builder.Services.AddScoped<IHashSenha, BcryptHashSenha>();
builder.Services.AddScoped<ITokenAutenticacao, JwtTokenAutenticacao>();
builder.Services.AddScoped<IAutorizacaoPermissao, AutorizacaoPermissao>();

var connectionString = builder.Configuration.GetConnectionString("AgendaE");
if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Services.AddDbContext<AgendaEDbContext>(options => options.UseMySQL(connectionString));
    builder.Services.AddScoped<IAgendamentoRepository, AgendamentoRepository>();
    builder.Services.AddScoped<IServicoRepository, ServicoRepository>();
    builder.Services.AddScoped<IDisponibilidadeAgenda, DisponibilidadeAgendaQuery>();
    builder.Services.AddScoped<IUsuarioAutenticacaoRepositorio, UsuarioAutenticacaoRepositorio>();
    builder.Services.AddScoped<IRefreshTokenRepositorio, RefreshTokenRepositorio>();
    builder.Services.AddScoped<ValidadorSessaoJwt>();
    builder.Services.AddScoped<IClienteRepository, ClienteRepository>();
    builder.Services.AddScoped<ITenantConfiguracaoRepository, TenantConfiguracaoRepository>();
    builder.Services.AddScoped<IConviteClienteRepositorio, ConviteClienteRepositorio>();
    builder.Services.AddScoped<IProfissionalRepository, ProfissionalRepository>();
    builder.Services.AddScoped<IProfissionalUnidadeRepository, ProfissionalUnidadeRepository>();
    builder.Services.AddScoped<IUnidadeRepository, UnidadeRepository>();
    builder.Services.AddScoped<IHorarioFuncionamentoUnidadeRepository, HorarioFuncionamentoUnidadeRepository>();
    builder.Services.AddScoped<IExcecaoHorarioUnidadeRepository, ExcecaoHorarioUnidadeRepository>();
    builder.Services.AddScoped<IDisponibilidadeProfissionalRepository, DisponibilidadeProfissionalRepository>();
    builder.Services.AddScoped<IBloqueioAgendaRepository, BloqueioAgendaRepository>();
    builder.Services.AddScoped<IIndisponibilidadeProfissionalRepository, IndisponibilidadeProfissionalRepository>();
    builder.Services.AddScoped<ReservaAgendamentoService>();
}

var isDevelopment = builder.Environment.IsDevelopment();
var configuredJwtKey = builder.Configuration["Authentication:Jwt:Key"];
var configuredJwtKeyIsValid = !string.IsNullOrWhiteSpace(configuredJwtKey) &&
    configuredJwtKey != "CHANGE_ME_IN_DEVELOPMENT" &&
    Encoding.UTF8.GetByteCount(configuredJwtKey) >= 32;
if (!configuredJwtKeyIsValid && !isDevelopment)
    throw new InvalidOperationException("Configure Authentication:Jwt:Key (mínimo 32 bytes) fora do ambiente de desenvolvimento.");

var jwtKey = configuredJwtKeyIsValid
    ? configuredJwtKey!
    : "AgendaE-Development-Jwt-Key-Only-Local-2026-Do-Not-Use-In-Production";
builder.Configuration["Authentication:Jwt:Key"] = jwtKey;
var jwtIssuer = builder.Configuration["Authentication:Jwt:Issuer"];
var jwtAudience = builder.Configuration["Authentication:Jwt:Audience"];
if (string.IsNullOrWhiteSpace(jwtIssuer) || string.IsNullOrWhiteSpace(jwtAudience))
    throw new InvalidOperationException("Configure Authentication:Jwt:Issuer e Audience.");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwtIssuer,
        ValidateAudience = true,
        ValidAudience = jwtAudience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30)
    };
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            if (context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null)
                return;

            try
            {
                var validador = context.HttpContext.RequestServices.GetRequiredService<ValidadorSessaoJwt>();
                if (!await validador.ValidarAsync(context.Principal, context.HttpContext.RequestAborted))
                    context.Fail("Sessão inválida.");
            }
            catch
            {
                context.Fail("Não foi possível validar a sessão.");
            }
        }
    };
});
builder.Services.AddAuthorization();
builder.Services.AddHealthChecks();
builder.Services.AddRateLimiter(options => options.AddFixedWindowLimiter("api", limiter =>
{
    limiter.PermitLimit = 120;
    limiter.Window = TimeSpan.FromMinutes(1);
    limiter.QueueLimit = 0;
}));
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
        .AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

var app = builder.Build();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
if (app.Environment.IsDevelopment() && !string.IsNullOrWhiteSpace(connectionString))
{
    var developmentTenantId = await DevelopmentDataSeeder.SeedAsync(connectionString);
    Console.WriteLine($"AgendaE Development seed pronto. TenantId: {developmentTenantId}");
}
app.UseHttpsRedirection();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");
app.Run();

public sealed class TenantContextHttp(IHttpContextAccessor accessor) : ITenantContext
{
    private ClaimsPrincipal? User => accessor.HttpContext?.User;
    public Guid? TenantId => ClaimGuid("tenant_id");
    public Guid? UsuarioId => ClaimGuid(ClaimTypes.NameIdentifier) ?? ClaimGuid("sub");
    public Guid? UnidadeId => ClaimGuid("unidade_id");
    public bool EstaAutenticado => User?.Identity?.IsAuthenticated == true;

    private Guid? ClaimGuid(string claimType) =>
        Guid.TryParse(User?.FindFirst(claimType)?.Value, out var value) ? value : null;
}
