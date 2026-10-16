namespace AgendaE.Dominio.Entidades;

public sealed class ConviteCliente : BaseEntity, ITenantEntity
{
    private ConviteCliente() { }

    public ConviteCliente(Guid tenantId, Guid clienteId, Guid criadoPorUsuarioId, string emailConvidado, string tokenHash, DateTimeOffset expiraEm)
    {
        if (tenantId == Guid.Empty || clienteId == Guid.Empty || criadoPorUsuarioId == Guid.Empty)
            throw new ArgumentException("Tenant, cliente e criador são obrigatórios.");
        if (string.IsNullOrWhiteSpace(emailConvidado)) throw new ArgumentException("E-mail obrigatório.", nameof(emailConvidado));
        if (string.IsNullOrWhiteSpace(tokenHash)) throw new ArgumentException("Hash do token obrigatório.", nameof(tokenHash));
        if (expiraEm <= DateTimeOffset.UtcNow) throw new ArgumentException("A expiração deve ser futura.", nameof(expiraEm));

        TenantId = tenantId;
        ClienteId = clienteId;
        CriadoPorUsuarioId = criadoPorUsuarioId;
        EmailConvidado = emailConvidado.Trim().ToLowerInvariant();
        TokenHash = tokenHash;
        ExpiraEm = expiraEm;
    }

    public Guid TenantId { get; private set; }
    public Guid ClienteId { get; private set; }
    public Guid CriadoPorUsuarioId { get; private set; }
    public string EmailConvidado { get; private set; } = null!;
    public string TokenHash { get; private set; } = null!;
    public DateTimeOffset ExpiraEm { get; private set; }
    public DateTimeOffset? UsadoEm { get; private set; }
    public DateTimeOffset? RevogadoEm { get; private set; }

    public bool EstaValido(DateTimeOffset agora) => UsadoEm is null && RevogadoEm is null && ExpiraEm > agora;
    public void Revogar(DateTimeOffset agora) => RevogadoEm ??= agora;
    public void MarcarUsado(DateTimeOffset agora)
    {
        if (!EstaValido(agora)) throw new InvalidOperationException("Convite inválido ou já utilizado.");
        UsadoEm = agora;
    }
}
