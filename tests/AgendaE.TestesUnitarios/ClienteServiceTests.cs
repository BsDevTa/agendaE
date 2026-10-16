using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Aplicacao.Servicos;
using AgendaE.Dominio.Entidades;

namespace AgendaE.TestesUnitarios;

public sealed class ClienteServiceTests
{
    [Fact]
    public async Task Criar_UsaTenantContextoEIgnoraTenantEnviadoComoCampoAdicional()
    {
        var tenantAutenticado = Guid.NewGuid();
        var tenantMalicioso = Guid.NewGuid();
        var repository = new ClienteRepositoryFake();
        var service = new ClienteService(repository, new TenantContextFake(tenantAutenticado));
        var json = $$"""{"nome":"Cliente","tenantId":"{{tenantMalicioso}}"}""";
        var request = System.Text.Json.JsonSerializer.Deserialize<CriarClienteRequest>(json, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!;

        var criado = await service.CriarAsync(request.Nome, null, null, null);

        Assert.Equal(tenantAutenticado, criado.TenantId);
        Assert.Equal(tenantAutenticado, Assert.Single(repository.Adicionados).TenantId);
    }

    private sealed record CriarClienteRequest(string Nome);

    private sealed class ClienteRepositoryFake : IClienteRepository
    {
        public List<Cliente> Adicionados { get; } = [];
        public Task<IReadOnlyList<Cliente>> ListarAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Cliente>>([]);
        public Task<Cliente?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<Cliente?>(null);
        public Task<Cliente?> ObterPorUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken = default) => Task.FromResult<Cliente?>(null);
        public Task AdicionarAsync(Cliente cliente, CancellationToken cancellationToken = default)
        {
            Adicionados.Add(cliente);
            return Task.CompletedTask;
        }
        public Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class TenantContextFake(Guid tenantId) : ITenantContext
    {
        public Guid? TenantId => tenantId;
        public Guid? UsuarioId => Guid.NewGuid();
        public Guid? UnidadeId => null;
        public bool EstaAutenticado => true;
    }
}
