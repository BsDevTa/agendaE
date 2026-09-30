namespace AgendaE.Dominio.Entidades;

public sealed class BloqueioAgenda : BaseEntity, ITenantEntity
{
    private BloqueioAgenda() { }

    public BloqueioAgenda(Guid tenantId, Guid unidadeId, DateTimeOffset inicio, DateTimeOffset fim,
        Guid? profissionalId = null, string? descricao = null)
    {
        if (tenantId == Guid.Empty || unidadeId == Guid.Empty) throw new ArgumentException("Tenant e unidade são obrigatórios.");
        if (profissionalId == Guid.Empty) throw new ArgumentException("Profissional inválido.", nameof(profissionalId));
        if (fim <= inicio) throw new ArgumentException("O término deve ocorrer após o início.", nameof(fim));
        TenantId = tenantId;
        UnidadeId = unidadeId;
        ProfissionalId = profissionalId;
        Inicio = inicio;
        Fim = fim;
        Descricao = string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim();
        Ativo = true;
    }

    public Guid TenantId { get; private set; }
    public Guid UnidadeId { get; private set; }
    public Guid? ProfissionalId { get; private set; }
    public DateTimeOffset Inicio { get; private set; }
    public DateTimeOffset Fim { get; private set; }
    public string? Descricao { get; private set; }
    public bool Ativo { get; private set; }
}
