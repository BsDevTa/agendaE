namespace AgendaE.Dominio.Entidades;

public enum TipoIndisponibilidadeProfissional { Folga, Ferias, Ausencia, Afastamento }

public sealed class IndisponibilidadeProfissional : BaseEntity, ITenantEntity
{
    private IndisponibilidadeProfissional() { }

    public IndisponibilidadeProfissional(Guid tenantId, Guid profissionalId, DateTimeOffset inicio, DateTimeOffset fim,
        TipoIndisponibilidadeProfissional tipo, string? descricao = null)
    {
        if (tenantId == Guid.Empty || profissionalId == Guid.Empty) throw new ArgumentException("Tenant e profissional são obrigatórios.");
        if (fim <= inicio) throw new ArgumentException("O término deve ocorrer após o início.", nameof(fim));
        TenantId = tenantId;
        ProfissionalId = profissionalId;
        Inicio = inicio;
        Fim = fim;
        Tipo = tipo;
        Descricao = string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim();
        Ativo = true;
    }

    public Guid TenantId { get; private set; }
    public Guid ProfissionalId { get; private set; }
    public DateTimeOffset Inicio { get; private set; }
    public DateTimeOffset Fim { get; private set; }
    public TipoIndisponibilidadeProfissional Tipo { get; private set; }
    public string? Descricao { get; private set; }
    public bool Ativo { get; private set; }
}
