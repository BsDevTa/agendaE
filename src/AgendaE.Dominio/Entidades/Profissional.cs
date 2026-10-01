namespace AgendaE.Dominio.Entidades;

public sealed class Profissional : BaseEntity, ITenantEntity
{
    private Profissional() { }

    public Profissional(Guid tenantId, string nome, Guid? usuarioId = null)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("Tenant obrigatório.", nameof(tenantId));
        if (string.IsNullOrWhiteSpace(nome)) throw new ArgumentException("Nome obrigatório.", nameof(nome));
        if (usuarioId == Guid.Empty) throw new ArgumentException("Usuário inválido.", nameof(usuarioId));

        TenantId = tenantId;
        Nome = nome.Trim();
        UsuarioId = usuarioId;
        Ativo = true;
    }

    public Guid TenantId { get; private set; }
    public string Nome { get; private set; } = null!;
    public Guid? UsuarioId { get; private set; }
    public UsuarioTenant? UsuarioTenant { get; private set; }
    public bool Ativo { get; private set; }

    public void AtualizarDados(string nome, Guid? usuarioId = null)
    {
        if (string.IsNullOrWhiteSpace(nome)) throw new ArgumentException("Nome obrigatório.", nameof(nome));
        if (usuarioId == Guid.Empty) throw new ArgumentException("Usuário inválido.", nameof(usuarioId));

        Nome = nome.Trim();
        UsuarioId = usuarioId;
        AtualizadoEm = DateTimeOffset.UtcNow;
    }

    public void AlterarStatus(bool ativo)
    {
        Ativo = ativo;
        AtualizadoEm = DateTimeOffset.UtcNow;
    }
}
