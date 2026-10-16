using System.Security.Cryptography;
using System.Text;
using AgendaE.Aplicacao.Abstracoes;

namespace AgendaE.Aplicacao.Servicos;

public sealed class ConviteClienteService(
    IConviteClienteRepositorio convites,
    ITenantContext tenantContext,
    IHashSenha hashSenha) : IConviteClienteService
{
    private static readonly TimeSpan Validade = TimeSpan.FromDays(7);

    public async Task<ConviteClienteCriado?> CriarAsync(Guid clienteId, CancellationToken cancellationToken = default)
    {
        if (clienteId == Guid.Empty || tenantContext.TenantId is not Guid tenantId || tenantContext.UsuarioId is not Guid usuarioId)
            return null;

        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var expiraEm = DateTimeOffset.UtcNow.Add(Validade);
        var criado = await convites.CriarAsync(clienteId, tenantId, usuarioId, Hash(token), expiraEm, cancellationToken);
        return criado ? new ConviteClienteCriado(token, expiraEm) : null;
    }

    public async Task<bool> AceitarAsync(string token, string? senha, Guid? usuarioAutenticadoId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 128) return false;
        if (usuarioAutenticadoId is null && senha is not null && (senha.Length < 12 || senha.Length > 128)) return false;
        var senhaHash = usuarioAutenticadoId is null && !string.IsNullOrWhiteSpace(senha)
            ? hashSenha.Gerar(senha)
            : null;
        return await convites.AceitarAsync(Hash(token), usuarioAutenticadoId, senhaHash, cancellationToken);
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
