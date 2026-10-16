using AgendaE.Dominio.Entidades;

namespace AgendaE.Aplicacao.Abstracoes;

public interface IUsuarioAutenticacaoRepositorio
{
    Task<(Usuario Usuario, UsuarioTenant Vinculo, bool TenantAtivo)?> ObterPorEmailETenantAsync(string email, Guid tenantId, CancellationToken cancellationToken = default);
    Task<DadosIdentidadeAutenticada?> ObterIdentidadeAsync(Guid usuarioId, Guid tenantId, CancellationToken cancellationToken = default);
}
