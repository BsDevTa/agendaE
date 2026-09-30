using AgendaE.Dominio.Enums;

namespace AgendaE.Dominio.Entidades;

public sealed class UsuarioTenant : BaseEntity, ITenantEntity
{
    private UsuarioTenant() { }

    public UsuarioTenant(Guid tenantId, Guid usuarioId, PerfilSistema perfil, Guid? unidadeId = null)
    {
        if (tenantId == Guid.Empty || usuarioId == Guid.Empty) throw new ArgumentException("Tenant e usuário são obrigatórios.");
        TenantId = tenantId;
        UsuarioId = usuarioId;
        Perfil = perfil;
        UnidadeId = unidadeId;
        Ativo = true;
    }

    public Guid TenantId { get; private set; }
    public Guid UsuarioId { get; private set; }
    public Usuario? Usuario { get; private set; }
    public PerfilSistema Perfil { get; private set; }
    public Guid? UnidadeId { get; private set; }
    public bool Ativo { get; private set; }
}
