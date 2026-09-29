namespace AgendaE.Aplicacao.Abstracoes;

public interface ITenantContext
{
    Guid? TenantId { get; }
    Guid? UsuarioId { get; }
    Guid? UnidadeId { get; }
    bool EstaAutenticado { get; }
}
