namespace AgendaE.Dominio.Entidades;

public sealed class DisponibilidadeProfissional : BaseEntity, ITenantEntity
{
    private DisponibilidadeProfissional() { }

    public DisponibilidadeProfissional(Guid tenantId, Guid profissionalId, Guid unidadeId, DayOfWeek diaSemana, TimeOnly inicio, TimeOnly fim)
    {
        HorarioFuncionamentoUnidade.ValidarIntervalo(tenantId, unidadeId, inicio, fim);
        if (profissionalId == Guid.Empty) throw new ArgumentException("Profissional obrigatório.", nameof(profissionalId));
        TenantId = tenantId;
        ProfissionalId = profissionalId;
        UnidadeId = unidadeId;
        DiaSemana = diaSemana;
        Inicio = inicio;
        Fim = fim;
        Ativo = true;
    }

    public Guid TenantId { get; private set; }
    public Guid ProfissionalId { get; private set; }
    public Guid UnidadeId { get; private set; }
    public DayOfWeek DiaSemana { get; private set; }
    public TimeOnly Inicio { get; private set; }
    public TimeOnly Fim { get; private set; }
    public bool Ativo { get; private set; }
}
