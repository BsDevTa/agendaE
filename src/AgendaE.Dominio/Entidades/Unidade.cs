namespace AgendaE.Dominio.Entidades;

public sealed class Unidade : BaseEntity, ITenantEntity
{
    private Unidade() { }

    public Unidade(Guid tenantId, Guid estabelecimentoId, string nome, string fusoHorario)
    {
        if (tenantId == Guid.Empty || estabelecimentoId == Guid.Empty) throw new ArgumentException("Tenant e estabelecimento são obrigatórios.");
        TenantId = tenantId;
        EstabelecimentoId = estabelecimentoId;
        Nome = string.IsNullOrWhiteSpace(nome) ? throw new ArgumentException("Nome obrigatório.", nameof(nome)) : nome.Trim();
        FusoHorario = string.IsNullOrWhiteSpace(fusoHorario) ? "America/Bahia" : fusoHorario.Trim();
        Ativo = true;
    }

    public Guid TenantId { get; private set; }
    public Guid EstabelecimentoId { get; private set; }
    public string Nome { get; private set; } = null!;
    public string FusoHorario { get; private set; } = "America/Bahia";
    public bool Ativo { get; private set; }

    public void AtualizarDados(Guid estabelecimentoId, string nome, string? fusoHorario)
    {
        if (estabelecimentoId == Guid.Empty) throw new ArgumentException("Estabelecimento obrigatório.", nameof(estabelecimentoId));
        if (string.IsNullOrWhiteSpace(nome)) throw new ArgumentException("Nome obrigatório.", nameof(nome));

        EstabelecimentoId = estabelecimentoId;
        Nome = nome.Trim();
        FusoHorario = string.IsNullOrWhiteSpace(fusoHorario) ? "America/Bahia" : fusoHorario.Trim();
        AtualizadoEm = DateTimeOffset.UtcNow;
    }

    public void AlterarStatus(bool ativo)
    {
        Ativo = ativo;
        AtualizadoEm = DateTimeOffset.UtcNow;
    }
}
