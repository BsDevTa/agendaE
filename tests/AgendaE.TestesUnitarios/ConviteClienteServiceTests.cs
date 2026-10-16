using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Aplicacao.Servicos;

namespace AgendaE.TestesUnitarios;

public sealed class ConviteClienteServiceTests
{
    [Fact]
    public async Task Criar_GeraTokenSeguroEPersisteSomenteHashComValidadeDeSeteDias()
    {
        var repository = new ConviteRepositoryFake();
        var service = new ConviteClienteService(repository, new TenantContextFake(), new HashSenhaFake());

        var convite = await service.CriarAsync(Guid.NewGuid());

        Assert.NotNull(convite);
        Assert.Equal(43, convite.Token.Length);
        Assert.NotEqual(convite.Token, repository.TokenHash);
        Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(convite.Token))), repository.TokenHash);
        Assert.InRange(convite.ExpiraEm - DateTimeOffset.UtcNow, TimeSpan.FromDays(6.99), TimeSpan.FromDays(7.01));
    }

    [Fact]
    public async Task Aceitar_HashDoTokenEHashDaSenhaSaoEnviadosAoRepositorio()
    {
        var repository = new ConviteRepositoryFake();
        var service = new ConviteClienteService(repository, new TenantContextFake(), new HashSenhaFake());
        const string token = "token-de-convite-de-teste-abcdefghijklmnopqrstuvwxyz";

        Assert.True(await service.AceitarAsync(token, "Senha-Segura-123", null));

        Assert.NotEqual(token, repository.TokenHash);
        Assert.Equal("bcrypt:Senha-Segura-123", repository.SenhaHash);
    }

    private sealed class ConviteRepositoryFake : IConviteClienteRepositorio
    {
        public string? TokenHash { get; private set; }
        public string? SenhaHash { get; private set; }

        public Task<bool> CriarAsync(Guid clienteId, Guid tenantId, Guid criadoPorUsuarioId, string tokenHash, DateTimeOffset expiraEm, CancellationToken cancellationToken = default)
        {
            TokenHash = tokenHash;
            return Task.FromResult(true);
        }

        public Task<bool> AceitarAsync(string tokenHash, Guid? usuarioAutenticadoId, string? senhaHashNovoUsuario, CancellationToken cancellationToken = default)
        {
            TokenHash = tokenHash;
            SenhaHash = senhaHashNovoUsuario;
            return Task.FromResult(true);
        }
    }

    private sealed class TenantContextFake : ITenantContext
    {
        public Guid? TenantId { get; } = Guid.NewGuid();
        public Guid? UsuarioId { get; } = Guid.NewGuid();
        public Guid? UnidadeId => null;
        public bool EstaAutenticado => true;
    }

    private sealed class HashSenhaFake : IHashSenha
    {
        public string Gerar(string senha) => $"bcrypt:{senha}";
        public bool Verificar(string senha, string hash) => hash == Gerar(senha);
    }
}
