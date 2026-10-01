using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Aplicacao.Servicos;
using AgendaE.Dominio.Entidades;

namespace AgendaE.TestesUnitarios;

public sealed class ServicoServiceTests
{
    [Fact]
    public async Task Criar_UsaTenantDoContextoMesmoSeJsonTiverTenantAdulterado()
    {
        var tenantAutenticado = Guid.NewGuid();
        var tenantMalicioso = Guid.NewGuid();
        var repository = new ServicoRepositoryFake();
        var service = new ServicoService(repository, new TenantContextFake(tenantAutenticado));
        var json = $$"""{"nome":"Corte","descricao":"Simples","duracaoMinutos":30,"preco":50,"tenantId":"{{tenantMalicioso}}"}""";
        var request = System.Text.Json.JsonSerializer.Deserialize<CriarServicoRequest>(json, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!;

        var criado = await service.CriarAsync(request.Nome, request.Descricao, request.DuracaoMinutos, request.Preco);

        Assert.Equal(tenantAutenticado, criado.TenantId);
        Assert.Equal(tenantAutenticado, Assert.Single(repository.Adicionados).TenantId);
    }

    private sealed record CriarServicoRequest(string Nome, string? Descricao, int DuracaoMinutos, decimal Preco);

    private sealed class ServicoRepositoryFake : IServicoRepository
    {
        public List<Servico> Adicionados { get; } = [];
        public Task<IReadOnlyList<Servico>> ListarAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Servico>>([]);
        public Task<Servico?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<Servico?>(null);
        public Task AdicionarAsync(Servico servico, CancellationToken cancellationToken = default)
        {
            Adicionados.Add(servico);
            return Task.CompletedTask;
        }
        public Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<Servico?> ObterAtivoAsync(Guid tenantId, Guid servicoId, CancellationToken cancellationToken = default) => Task.FromResult<Servico?>(null);
    }

    private sealed class TenantContextFake(Guid tenantId) : ITenantContext
    {
        public Guid? TenantId => tenantId;
        public Guid? UsuarioId => Guid.NewGuid();
        public Guid? UnidadeId => null;
        public bool EstaAutenticado => true;
    }
}
