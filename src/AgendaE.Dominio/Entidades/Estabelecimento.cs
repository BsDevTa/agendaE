namespace AgendaE.Dominio.Entidades;

public sealed class Estabelecimento : BaseEntity, ITenantEntity
{
    private Estabelecimento() { }

    public Estabelecimento(Guid tenantId, string nomeFantasia, string slug)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("Tenant obrigatório.", nameof(tenantId));
        TenantId = tenantId;
        NomeFantasia = string.IsNullOrWhiteSpace(nomeFantasia) ? throw new ArgumentException("Nome obrigatório.", nameof(nomeFantasia)) : nomeFantasia.Trim();
        Slug = string.IsNullOrWhiteSpace(slug) ? throw new ArgumentException("Slug obrigatório.", nameof(slug)) : slug.Trim().ToLowerInvariant();
        Ativo = true;
    }

    public Guid TenantId { get; private set; }
    public string NomeFantasia { get; private set; } = null!;
    public string Slug { get; private set; } = null!;
    public string? Descricao { get; private set; }
    public string? Telefone { get; private set; }
    public string? WhatsApp { get; private set; }
    public string? Email { get; private set; }
    public string? Endereco { get; private set; }
    public string? Numero { get; private set; }
    public string? Complemento { get; private set; }
    public string? Bairro { get; private set; }
    public string? Cidade { get; private set; }
    public string? Estado { get; private set; }
    public string? Cep { get; private set; }
    public string? LogoUrl { get; private set; }
    public string? CorPrincipal { get; private set; }
    public bool Ativo { get; private set; }
}
