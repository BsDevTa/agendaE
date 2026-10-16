using System.Security.Cryptography;
using System.Text;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Aplicacao.Servicos;
using AgendaE.Dominio.Entidades;
using AgendaE.Dominio.Enums;
using AgendaE.Infraestrutura.Seguranca;
using System.Security.Claims;

namespace AgendaE.TestesUnitarios;

public sealed class RefreshTokenServiceTests
{
    [Fact]
    public async Task Renovacao_RotacionaTokenERejeitaReutilizacao()
    {
        var (service, repository, usuario, vinculo) = CriarServico();
        var login = await service.AutenticarAsync(usuario.Email, "senha", vinculo.TenantId);

        var renovado = await service.RenovarAsync(login.RefreshToken!);
        var reutilizado = await service.RenovarAsync(login.RefreshToken!);

        Assert.True(renovado.Sucesso);
        Assert.NotEqual(login.RefreshToken, renovado.RefreshToken);
        Assert.False(reutilizado.Sucesso);
        Assert.NotEqual(login.RefreshToken, repository.ObterHash(login.RefreshToken!));
    }

    [Fact]
    public async Task Renovacao_RejeitaTokenDesconhecidoExpiradoEContasInativas()
    {
        var (service, repository, usuario, vinculo) = CriarServico();
        Assert.False((await service.RenovarAsync("token-desconhecido" )).Sucesso);

        var login = await service.AutenticarAsync(usuario.Email, "senha", vinculo.TenantId);
        repository.UsuarioAtivo = false;
        Assert.False((await service.RenovarAsync(login.RefreshToken!)).Sucesso);
        repository.UsuarioAtivo = true;
        repository.VinculoAtivo = false;
        Assert.False((await service.RenovarAsync(login.RefreshToken!)).Sucesso);
        repository.VinculoAtivo = true;
        repository.TenantAtivo = false;
        Assert.False((await service.RenovarAsync(login.RefreshToken!)).Sucesso);
        repository.TenantAtivo = true;
        repository.ExpirarTudo();
        Assert.False((await service.RenovarAsync(login.RefreshToken!)).Sucesso);
    }

    [Fact]
    public async Task RenovacaoConcorrente_ConsomeTokenUmaUnicaVez()
    {
        var (service, _, usuario, vinculo) = CriarServico();
        var login = await service.AutenticarAsync(usuario.Email, "senha", vinculo.TenantId);

        var respostas = await Task.WhenAll(
            service.RenovarAsync(login.RefreshToken!),
            service.RenovarAsync(login.RefreshToken!));

        Assert.Single(respostas, resposta => resposta.Sucesso);
        Assert.Single(respostas, resposta => !resposta.Sucesso);
    }

    [Fact]
    public async Task Revogacao_InvalidaSomenteASessaoDoTokenApresentado()
    {
        var (service, _, usuario, vinculo) = CriarServico();
        var sessaoA = await service.AutenticarAsync(usuario.Email, "senha", vinculo.TenantId);
        var sessaoB = await service.AutenticarAsync(usuario.Email, "senha", vinculo.TenantId);

        Assert.True(await service.RevogarAsync(sessaoA.RefreshToken!));
        Assert.False((await service.RenovarAsync(sessaoA.RefreshToken!)).Sucesso);
        Assert.True((await service.RenovarAsync(sessaoB.RefreshToken!)).Sucesso);
    }

    [Fact]
    public async Task JwtSessaoValidador_RejeitaSessaoRevogadaEFalhaFechadoQuandoRepositorioIndisponivel()
    {
        var (service, repository, usuario, vinculo) = CriarServico();
        var login = await service.AutenticarAsync(usuario.Email, "senha", vinculo.TenantId);
        var sessaoId = repository.ObterSessaoId(login.RefreshToken!);
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim("sid", sessaoId.ToString()),
            new Claim("sub", usuario.Id.ToString()),
            new Claim("tenant_id", vinculo.TenantId.ToString())
        ], "Bearer"));
        var validador = new ValidadorSessaoJwt(repository);

        Assert.True(await validador.ValidarAsync(principal));
        Assert.True(await service.RevogarAsync(login.RefreshToken!));
        Assert.False(await validador.ValidarAsync(principal));

        repository.FalharValidacao = true;
        Assert.False(await validador.ValidarAsync(principal));
    }

    private static (AuthenticationService Service, RefreshTokenRepositoryFake Repository, Usuario Usuario, UsuarioTenant Vinculo) CriarServico()
    {
        var tenantId = Guid.NewGuid();
        var usuario = new Usuario("refresh@agendae.test", "Refresh Teste");
        var senha = new FakeHashSenha();
        typeof(Usuario).GetProperty(nameof(Usuario.SenhaHash))!.SetValue(usuario, "hash-senha");
        var vinculo = new UsuarioTenant(tenantId, usuario.Id, PerfilSistema.Proprietario);
        var repository = new RefreshTokenRepositoryFake(usuario, vinculo);
        var service = new AuthenticationService(new UsuarioAutenticacaoRepositoryFake(usuario, vinculo), senha, new TokenFactoryFake(), repository);
        return (service, repository, usuario, vinculo);
    }

    private sealed class FakeHashSenha : IHashSenha
    {
        public string Gerar(string senha) => "hash-senha";
        public bool Verificar(string senha, string hash) => senha == "senha" && hash == "hash-senha";
    }

    private sealed class TokenFactoryFake : ITokenAutenticacao
    {
        private int _counter;
        public TokenAutenticacao Gerar(Usuario usuario, UsuarioTenant vinculo, Guid sessaoId)
        {
            var id = Interlocked.Increment(ref _counter);
            return new($"access-{id}", DateTimeOffset.UtcNow.AddMinutes(10), $"refresh-{id}", DateTimeOffset.UtcNow.AddDays(30));
        }
    }

    private sealed class UsuarioAutenticacaoRepositoryFake(Usuario usuario, UsuarioTenant vinculo) : IUsuarioAutenticacaoRepositorio
    {
        public Task<DadosIdentidadeAutenticada?> ObterIdentidadeAsync(Guid usuarioId, Guid tenantId, CancellationToken cancellationToken = default) =>
            Task.FromResult<DadosIdentidadeAutenticada?>(null);

        public Task<(Usuario Usuario, UsuarioTenant Vinculo, bool TenantAtivo)?> ObterPorEmailETenantAsync(string email, Guid tenantId, CancellationToken cancellationToken = default) =>
            Task.FromResult<(Usuario, UsuarioTenant, bool)?>(email == usuario.Email && tenantId == vinculo.TenantId ? (usuario, vinculo, true) : null);
    }

    private sealed class RefreshTokenRepositoryFake(Usuario usuario, UsuarioTenant vinculo) : IRefreshTokenRepositorio
    {
        private readonly object _sync = new();
        private readonly Dictionary<string, TokenRow> _tokens = new(StringComparer.Ordinal);
        public bool UsuarioAtivo { get; set; } = true;
        public bool VinculoAtivo { get; set; } = true;
        public bool TenantAtivo { get; set; } = true;
        public bool FalharValidacao { get; set; }

        public Task SalvarAsync(Guid usuarioId, Guid tenantId, Guid sessaoId, string tokenHash, DateTimeOffset expiraEm, CancellationToken cancellationToken = default)
        {
            lock (_sync) _tokens[tokenHash] = new(tokenHash, sessaoId, expiraEm);
            return Task.CompletedTask;
        }

        public Task<(Usuario Usuario, UsuarioTenant Vinculo, Guid SessaoId)?> ObterSessaoValidaAsync(string tokenHash, CancellationToken cancellationToken = default)
        {
            lock (_sync)
            {
                if (!ContasAtivas || !_tokens.TryGetValue(tokenHash, out var row) || !row.Valido)
                    return Task.FromResult<(Usuario, UsuarioTenant, Guid)?>(null);
                return Task.FromResult<(Usuario, UsuarioTenant, Guid)?>((usuario, vinculo, row.SessaoId));
            }
        }

        public Task<bool> RotacionarAsync(string tokenHashAtual, string novoTokenHash, DateTimeOffset novaExpiracao, CancellationToken cancellationToken = default)
        {
            lock (_sync)
            {
                if (!ContasAtivas || !_tokens.TryGetValue(tokenHashAtual, out var row) || !row.Valido)
                    return Task.FromResult(false);
                row.Consumido = true;
                _tokens[novoTokenHash] = new(novoTokenHash, row.SessaoId, novaExpiracao);
                return Task.FromResult(true);
            }
        }

        public Task<bool> RevogarSessaoAsync(string tokenHash, CancellationToken cancellationToken = default)
        {
            lock (_sync)
            {
                if (!_tokens.TryGetValue(tokenHash, out var row)) return Task.FromResult(false);
                foreach (var token in _tokens.Values.Where(x => x.SessaoId == row.SessaoId)) token.Revogado = true;
                return Task.FromResult(true);
            }
        }

        public Task<bool> SessaoAtivaAsync(Guid sessaoId, Guid usuarioId, Guid tenantId, CancellationToken cancellationToken = default)
        {
            if (FalharValidacao) throw new InvalidOperationException("Falha simulada no armazenamento.");
            lock (_sync)
                return Task.FromResult(ContasAtivas && usuarioId == usuario.Id && tenantId == vinculo.TenantId &&
                    _tokens.Values.Any(x => x.SessaoId == sessaoId && x.Valido));
        }

        public string? ObterHash(string rawToken) => _tokens.Keys.SingleOrDefault(hash => hash == Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken))));
        public Guid ObterSessaoId(string rawToken) => _tokens[Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)))].SessaoId;
        public void ExpirarTudo() { lock (_sync) foreach (var token in _tokens.Values) token.ExpiraEm = DateTimeOffset.UtcNow.AddSeconds(-1); }
        private bool ContasAtivas => UsuarioAtivo && VinculoAtivo && TenantAtivo;

        private sealed class TokenRow(string hash, Guid sessaoId, DateTimeOffset expiraEm)
        {
            public string Hash { get; } = hash;
            public Guid SessaoId { get; } = sessaoId;
            public DateTimeOffset ExpiraEm { get; set; } = expiraEm;
            public bool Consumido { get; set; }
            public bool Revogado { get; set; }
            public bool Valido => !Consumido && !Revogado && ExpiraEm > DateTimeOffset.UtcNow;
        }
    }
}
