using System.Security.Claims;
using System.Text;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Infraestrutura.Persistencia;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantContext, TenantContextHttp>();

var connectionString = builder.Configuration.GetConnectionString("AgendaE");
if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Services.AddDbContext<AgendaEDbContext>(options => options.UseMySQL(connectionString));
    builder.Services.AddScoped<IAgendamentoRepository, AgendamentoRepository>();
}

var jwtKey = builder.Configuration["Authentication:Jwt:Key"];
if (!string.IsNullOrWhiteSpace(jwtKey))
{
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Authentication:Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Authentication:Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
}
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
