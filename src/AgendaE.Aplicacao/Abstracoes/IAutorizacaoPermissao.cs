namespace AgendaE.Aplicacao.Abstracoes;

public interface IAutorizacaoPermissao
{
    Task<bool> TemPermissaoAsync(Guid usuarioId, Guid tenantId, string permissao, CancellationToken cancellationToken = default);
}
