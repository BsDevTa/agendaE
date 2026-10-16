namespace AgendaE.Dominio.Entidades;

public sealed class Cliente : BaseEntity, ITenantEntity
{
    private Cliente() { }

    public Cliente(Guid tenantId, string nome, string? email = null, string? telefone = null, string? documento = null)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("Tenant obrigatório.", nameof(tenantId));
        if (string.IsNullOrWhiteSpace(nome)) throw new ArgumentException("Nome obrigatório.", nameof(nome));

        TenantId = tenantId;
        Nome = nome.Trim();
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        Telefone = string.IsNullOrWhiteSpace(telefone) ? null : telefone.Trim();
        Documento = string.IsNullOrWhiteSpace(documento) ? null : documento.Trim();
        Ativo = true;
    }

    public Guid TenantId { get; private set; }
    public Guid? UsuarioId { get; private set; }
    public string Nome { get; private set; } = null!;
    public string? Email { get; private set; }
    public string? Telefone { get; private set; }
    public string? Documento { get; private set; }
    public bool Ativo { get; private set; }

    public void AtualizarDados(string nome, string? email, string? telefone, string? documento)
    {
        if (string.IsNullOrWhiteSpace(nome)) throw new ArgumentException("Nome obrigatório.", nameof(nome));

        Nome = nome.Trim();
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        Telefone = string.IsNullOrWhiteSpace(telefone) ? null : telefone.Trim();
        Documento = string.IsNullOrWhiteSpace(documento) ? null : documento.Trim();
        AtualizadoEm = DateTimeOffset.UtcNow;
    }

    public void AlterarStatus(bool ativo)
    {
        Ativo = ativo;
        AtualizadoEm = DateTimeOffset.UtcNow;
    }

    public void VincularUsuario(Guid usuarioId)
    {
        if (usuarioId == Guid.Empty) throw new ArgumentException("Usuário obrigatório.", nameof(usuarioId));
        if (UsuarioId.HasValue && UsuarioId != usuarioId)
            throw new InvalidOperationException("O cliente já está vinculado a outro usuário.");
        UsuarioId = usuarioId;
        AtualizadoEm = DateTimeOffset.UtcNow;
    }
}
