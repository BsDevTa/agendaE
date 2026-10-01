namespace AgendaE.Dominio.Entidades;

public sealed class ExcecaoHorarioUnidade : BaseEntity, ITenantEntity
{
    private ExcecaoHorarioUnidade() { }

    public ExcecaoHorarioUnidade(Guid tenantId, Guid unidadeId, DateOnly data, TimeOnly? inicio, TimeOnly? fim,
        bool fechada = false, string? descricao = null)
    {
        if (tenantId == Guid.Empty || unidadeId == Guid.Empty) throw new ArgumentException("Tenant e unidade são obrigatórios.");
        if (fechada && (inicio.HasValue || fim.HasValue)) throw new ArgumentException("Exceção fechada não aceita intervalo.");
        if (!fechada && (!inicio.HasValue || !fim.HasValue || fim.Value <= inicio.Value))
            throw new ArgumentException("Exceção aberta exige intervalo válido.");
        TenantId = tenantId;
        UnidadeId = unidadeId;
        Data = data;
        Inicio = inicio;
        Fim = fim;
        Fechada = fechada;
        Descricao = string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim();
        Ativo = true;
    }

    public Guid TenantId { get; private set; }
    public Guid UnidadeId { get; private set; }
    public DateOnly Data { get; private set; }
    public TimeOnly? Inicio { get; private set; }
    public TimeOnly? Fim { get; private set; }
    public bool Fechada { get; private set; }
    public string? Descricao { get; private set; }
    public bool Ativo { get; private set; }

    public void AtualizarDados(DateOnly data, TimeOnly? inicio, TimeOnly? fim, bool fechada, string? descricao)
    {
        if (fechada && (inicio.HasValue || fim.HasValue)) throw new ArgumentException("Exceção fechada não aceita intervalo.");
        if (!fechada && (!inicio.HasValue || !fim.HasValue || fim.Value <= inicio.Value))
            throw new ArgumentException("Exceção aberta exige intervalo válido.");

        Data = data;
        Inicio = inicio;
        Fim = fim;
        Fechada = fechada;
        Descricao = string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim();
        AtualizadoEm = DateTimeOffset.UtcNow;
    }
}
