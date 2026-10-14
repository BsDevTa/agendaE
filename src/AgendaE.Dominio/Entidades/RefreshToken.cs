namespace AgendaE.Dominio.Entidades;

public sealed class RefreshToken : BaseEntity, ITenantEntity
{
    private RefreshToken() { }

    public RefreshToken(Guid usuarioId, Guid tenantId, Guid sessaoId, string tokenHash, DateTimeOffset expiraEm)
    {
        if (usuarioId == Guid.Empty || tenantId == Guid.Empty || sessaoId == Guid.Empty)
            throw new ArgumentException("Usuário, tenant e sessão são obrigatórios.");
        if (string.IsNullOrWhiteSpace(tokenHash))
            throw new ArgumentException("Hash do refresh token obrigatório.", nameof(tokenHash));
        UsuarioId = usuarioId;
        TenantId = tenantId;
        SessaoId = sessaoId;
        TokenHash = tokenHash;
        ExpiraEm = expiraEm;
    }

    public Guid UsuarioId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid SessaoId { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public DateTimeOffset ExpiraEm { get; private set; }
    public DateTimeOffset? ConsumidoEm { get; private set; }
    public DateTimeOffset? RevogadoEm { get; private set; }

    public void Consumir(DateTimeOffset agora) => ConsumidoEm = agora;
    public void Revogar(DateTimeOffset agora) => RevogadoEm = agora;
}
