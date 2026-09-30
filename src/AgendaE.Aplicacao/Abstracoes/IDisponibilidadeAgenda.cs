using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public enum MotivoIndisponibilidadeAgenda
{
    ParametrosInvalidos,
    UnidadeInexistenteOuInativa,
    ForaDoHorarioDaUnidade,
    ProfissionalInexistenteOuInativo,
    ProfissionalIndisponivel,
    Bloqueio,
    IndisponibilidadeProfissional,
    Conflito,
    FusoHorarioDaUnidadeInvalido
}

public sealed record ResultadoDisponibilidade(
    bool Disponivel,
    MotivoIndisponibilidadeAgenda? Motivo = null,
    TipoIndisponibilidadeProfissional? TipoIndisponibilidade = null);

public interface IDisponibilidadeAgenda
{
    Task<ResultadoDisponibilidade> VerificarAsync(
        Guid tenantId,
        Guid unidadeId,
        Guid profissionalId,
        DateTimeOffset inicio,
        DateTimeOffset fim,
        CancellationToken cancellationToken = default);
}
