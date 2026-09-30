namespace AgendaE.Dominio.Entidades;

public sealed class ProfissionalUnidade : BaseEntity, ITenantEntity
{
    private ProfissionalUnidade() { }

    public ProfissionalUnidade(Guid tenantId, Guid profissionalId, Guid unidadeId)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("Tenant obrigatório.", nameof(tenantId));
        if (profissionalId == Guid.Empty) throw new ArgumentException("Profissional obrigatório.", nameof(profissionalId));
        if (unidadeId == Guid.Empty) throw new ArgumentException("Unidade obrigatória.", nameof(unidadeId));

        TenantId = tenantId;
        ProfissionalId = profissionalId;
        UnidadeId = unidadeId;
        Ativo = true;
    }

    public Guid TenantId { get; private set; }
    public Guid ProfissionalId { get; private set; }
    public Guid UnidadeId { get; private set; }
    public bool Ativo { get; private set; }
}
