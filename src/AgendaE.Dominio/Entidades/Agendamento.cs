namespace AgendaE.Dominio.Entidades;

public sealed class Agendamento : BaseEntity, ITenantEntity
{
    private Agendamento() { }

    public Agendamento(Guid tenantId, Guid unidadeId, Guid profissionalId, Guid clienteId,
        DateTimeOffset inicio, DateTimeOffset fim)
    {
        if (tenantId == Guid.Empty || unidadeId == Guid.Empty || profissionalId == Guid.Empty || clienteId == Guid.Empty)
            throw new ArgumentException("Tenant, unidade, profissional e cliente são obrigatórios.");
        if (fim <= inicio) throw new ArgumentException("O término deve ocorrer após o início.");
        TenantId = tenantId;
        UnidadeId = unidadeId;
        ProfissionalId = profissionalId;
        ClienteId = clienteId;
        Inicio = inicio;
        Fim = fim;
        Status = StatusAgendamento.Confirmado;
    }

    public Guid TenantId { get; private set; }
    public Guid UnidadeId { get; private set; }
    public Guid ProfissionalId { get; private set; }
    public Guid ClienteId { get; private set; }
    public DateTimeOffset Inicio { get; private set; }
    public DateTimeOffset Fim { get; private set; }
    public StatusAgendamento Status { get; private set; }

    public bool Sobrepoe(DateTimeOffset inicio, DateTimeOffset fim) =>
        Status != StatusAgendamento.Cancelado && Inicio < fim && Fim > inicio;

    public void Cancelar() => Status = StatusAgendamento.Cancelado;
}

public enum StatusAgendamento { Confirmado, Cancelado, Concluido }
