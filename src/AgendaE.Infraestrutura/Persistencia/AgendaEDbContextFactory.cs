using System.Text.Json;
using AgendaE.Aplicacao.Abstracoes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class AgendaEDbContextFactory : IDesignTimeDbContextFactory<AgendaEDbContext>
{
    public AgendaEDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__AgendaE")
            ?? LerConnectionStringDosAppSettings();

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "A connection string 'ConnectionStrings:AgendaE' precisa estar configurada nos appsettings da API ou na variável de ambiente ConnectionStrings__AgendaE.");

        var options = new DbContextOptionsBuilder<AgendaEDbContext>()
            .UseMySQL(connectionString)
            .Options;

        return new AgendaEDbContext(options, new TenantContextDesignTime());
    }

    private static string? LerConnectionStringDosAppSettings()
    {
        var apiDirectory = EncontrarDiretorioDaApi();
        var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
            ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? "Production";

        var connectionString = LerConnectionString(Path.Combine(apiDirectory, "appsettings.json"));
        var environmentSettings = Path.Combine(apiDirectory, $"appsettings.{environment}.json");
        return LerConnectionString(environmentSettings) ?? connectionString;
    }

    private static string EncontrarDiretorioDaApi()
    {
        foreach (var root in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            for (var directory = new DirectoryInfo(root); directory is not null; directory = directory.Parent)
            {
                var apiDirectory = Path.Combine(directory.FullName, "src", "AgendaE.Api");
                if (File.Exists(Path.Combine(apiDirectory, "appsettings.json")))
                    return apiDirectory;

                apiDirectory = Path.Combine(directory.FullName, "AgendaE.Api");
                if (File.Exists(Path.Combine(apiDirectory, "appsettings.json")))
                    return apiDirectory;

                if (directory.Name.Equals("AgendaE.Api", StringComparison.OrdinalIgnoreCase) &&
                    File.Exists(Path.Combine(directory.FullName, "appsettings.json")))
                    return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Não foi possível localizar os appsettings do projeto AgendaE.Api.");
    }

    private static string? LerConnectionString(string path)
    {
        if (!File.Exists(path))
            return null;

        using var document = JsonDocument.Parse(File.ReadAllText(path));
        if (!TryGetProperty(document.RootElement, "ConnectionStrings", out var connectionStrings) ||
            !TryGetProperty(connectionStrings, "AgendaE", out var value) ||
            value.ValueKind != JsonValueKind.String)
            return null;

        return value.GetString();
    }

    private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private sealed class TenantContextDesignTime : ITenantContext
    {
        public Guid? TenantId => null;
        public Guid? UsuarioId => null;
        public Guid? UnidadeId => null;
        public bool EstaAutenticado => false;
    }
}
