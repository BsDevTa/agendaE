using AgendaE.Dominio.Enums;

namespace AgendaE.Dominio.Entidades;

public sealed class ModuloEstabelecimento : BaseEntity, ITenantEntity
{
    private ModuloEstabelecimento() { }

    public ModuloEstabelecimento(Guid tenantId, Guid estabelecimentoId, Modulo modulo)
    {
        if (tenantId == Guid.Empty || estabelecimentoId == Guid.Empty)
            throw new ArgumentException("Tenant e estabelecimento são obrigatórios.");
        TenantId = tenantId;
        EstabelecimentoId = estabelecimentoId;
        Modulo = modulo;
        Ativo = true;
        AtivadoEm = DateTimeOffset.UtcNow;
    }

    public Guid TenantId { get; private set; }
    public Guid EstabelecimentoId { get; private set; }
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
