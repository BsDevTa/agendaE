namespace AgendaE.Dominio.Entidades;

public sealed class Usuario : BaseEntity
{
    private Usuario() { }

    public Usuario(string email, string nome)
    {
        Email = string.IsNullOrWhiteSpace(email) ? throw new ArgumentException("E-mail obrigatório.", nameof(email)) : email.Trim().ToLowerInvariant();
        Nome = string.IsNullOrWhiteSpace(nome) ? throw new ArgumentException("Nome obrigatório.", nameof(nome)) : nome.Trim();
        Ativo = true;
    }

    public string Email { get; private set; } = null!;
    public string Nome { get; private set; } = null!;
    public string? SenhaHash { get; private set; }
    public bool Ativo { get; private set; }

    public void DefinirSenhaHash(string senhaHash)
    {
        if (string.IsNullOrWhiteSpace(senhaHash)) throw new ArgumentException("Hash da senha obrigatório.", nameof(senhaHash));
        SenhaHash = senhaHash;
    }
}
