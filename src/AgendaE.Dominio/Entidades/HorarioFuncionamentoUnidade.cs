namespace AgendaE.Dominio.Entidades;

public sealed class HorarioFuncionamentoUnidade : BaseEntity, ITenantEntity
{
    private HorarioFuncionamentoUnidade() { }

    public HorarioFuncionamentoUnidade(Guid tenantId, Guid unidadeId, DayOfWeek diaSemana, TimeOnly inicio, TimeOnly fim)
    {
        ValidarIntervalo(tenantId, unidadeId, inicio, fim);
        TenantId = tenantId;
        UnidadeId = unidadeId;
        DiaSemana = diaSemana;
        Inicio = inicio;
        Fim = fim;
        Ativo = true;
    }

    public Guid TenantId { get; private set; }
    public Guid UnidadeId { get; private set; }
    public DayOfWeek DiaSemana { get; private set; }
    public TimeOnly Inicio { get; private set; }
    public TimeOnly Fim { get; private set; }
    public bool Ativo { get; private set; }

    public void AtualizarDados(DayOfWeek diaSemana, TimeOnly inicio, TimeOnly fim)
    {
        if (fim <= inicio) throw new ArgumentException("O horário final deve ser posterior ao inicial.", nameof(fim));
        DiaSemana = diaSemana;
        Inicio = inicio;
        Fim = fim;
        AtualizadoEm = DateTimeOffset.UtcNow;
    }

    internal static void ValidarIntervalo(Guid tenantId, Guid unidadeId, TimeOnly inicio, TimeOnly fim)
    {
        if (tenantId == Guid.Empty || unidadeId == Guid.Empty) throw new ArgumentException("Tenant e unidade são obrigatórios.");
        if (fim <= inicio) throw new ArgumentException("O horário final deve ser posterior ao inicial.", nameof(fim));
    }
}
