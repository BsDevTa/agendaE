namespace AgendaE.Dominio.Entidades;

public sealed class Servico : BaseEntity, ITenantEntity
{
    private Servico() { }

    public Servico(Guid tenantId, string nome, int duracaoMinutos, decimal preco, string? descricao = null)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("Tenant obrigatório.", nameof(tenantId));
        ValidarDados(nome, duracaoMinutos, preco);

        TenantId = tenantId;
        DefinirDados(nome, duracaoMinutos, preco, descricao);
        Ativo = true;
    }

    public Guid TenantId { get; private set; }
    public string Nome { get; private set; } = null!;
    public string? Descricao { get; private set; }
    public int DuracaoMinutos { get; private set; }
    public decimal Preco { get; private set; }
    public bool Ativo { get; private set; }

    public void AtualizarDados(string nome, int duracaoMinutos, decimal preco, string? descricao = null)
    {
        ValidarDados(nome, duracaoMinutos, preco);
        DefinirDados(nome, duracaoMinutos, preco, descricao);
        AtualizadoEm = DateTimeOffset.UtcNow;
    }

    public void AlterarStatus(bool ativo)
    {
        Ativo = ativo;
        AtualizadoEm = DateTimeOffset.UtcNow;
    }

    private void DefinirDados(string nome, int duracaoMinutos, decimal preco, string? descricao)
    {
        Nome = nome.Trim();
        DuracaoMinutos = duracaoMinutos;
        Preco = preco;
        Descricao = string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim();
    }

    private static void ValidarDados(string nome, int duracaoMinutos, decimal preco)
    {
        if (string.IsNullOrWhiteSpace(nome)) throw new ArgumentException("Nome obrigatório.", nameof(nome));
        if (duracaoMinutos <= 0) throw new ArgumentOutOfRangeException(nameof(duracaoMinutos), "A duração deve ser maior que zero.");
        if (preco < 0) throw new ArgumentOutOfRangeException(nameof(preco), "O preço não pode ser negativo.");
    }
}
