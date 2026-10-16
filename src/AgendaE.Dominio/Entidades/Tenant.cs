using AgendaE.Dominio.Enums;

namespace AgendaE.Dominio.Entidades;

public sealed class Tenant : BaseEntity
{
    private Tenant() { }

    public Tenant(string nome, string slug, TipoNegocio tipoNegocio, string fusoHorario = "America/Bahia")
    {
        Nome = Exigir(nome, nameof(nome));
        Slug = Exigir(slug, nameof(slug)).ToLowerInvariant();
        TipoNegocio = tipoNegocio;
        FusoHorario = Exigir(fusoHorario, nameof(fusoHorario));
        Ativo = true;
    }

    public string Nome { get; private set; } = null!;
    public string? RazaoSocial { get; private set; }
    public string? Documento { get; private set; }
    public string? Email { get; private set; }
    public string? Telefone { get; private set; }
    public string Slug { get; private set; } = null!;
    public TipoNegocio TipoNegocio { get; private set; }
    public string FusoHorario { get; private set; } = "America/Bahia";
    public bool Ativo { get; private set; }
    public int IntervaloAgendamentoMinutos { get; private set; } = 15;

    public static bool IntervaloAgendamentoValido(int minutos) => minutos is 5 or 10 or 12 or 15 or 20 or 30 or 60;

    public void AtualizarIntervaloAgendamento(int minutos)
    {
        if (!IntervaloAgendamentoValido(minutos))
            throw new ArgumentOutOfRangeException(nameof(minutos), "O intervalo deve ser 5, 10, 12, 15, 20, 30 ou 60 minutos.");
        IntervaloAgendamentoMinutos = minutos;
        AtualizadoEm = DateTimeOffset.UtcNow;
    }

    public void AtualizarFusoHorario(string fusoHorario)
    {
        FusoHorario = Exigir(fusoHorario, nameof(fusoHorario));
        AtualizadoEm = DateTimeOffset.UtcNow;
    }

    private static string Exigir(string value, string parameter) =>
        string.IsNullOrWhiteSpace(value) ? throw new ArgumentException("O valor é obrigatório.", parameter) : value.Trim();
}
