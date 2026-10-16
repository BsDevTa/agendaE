using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public interface ITenantConfiguracaoRepository
{
    Task<Tenant?> ObterAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task SalvarAsync(CancellationToken cancellationToken = default);
}
