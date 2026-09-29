using AgendaE.Dominio.Enums;

namespace AgendaE.Dominio.Entidades;

public sealed class ModuloTenant : BaseEntity, ITenantEntity
{
    private ModuloTenant() { }

    public ModuloTenant(Guid tenantId, Modulo modulo)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("Tenant obrigatório.", nameof(tenantId));
        TenantId = tenantId;
        Modulo = modulo;
        Ativo = true;
        AtivadoEm = DateTimeOffset.UtcNow;
    }

    public Guid TenantId { get; private set; }
    public Modulo Modulo { get; private set; }
    public bool Ativo { get; private set; }
    public DateTimeOffset? AtivadoEm { get; private set; }
    public DateTimeOffset? DesativadoEm { get; private set; }

    public void Desativar()
    {
        if (!Ativo) return;
        Ativo = false;
        DesativadoEm = DateTimeOffset.UtcNow;
    }
}
