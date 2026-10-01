using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class ServicoRepository(AgendaEDbContext dbContext) : IServicoRepository
{
    public async Task<IReadOnlyList<Servico>> ListarAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Servicos.AsNoTracking().ToListAsync(cancellationToken);

    public Task<Servico?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Servicos.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task AdicionarAsync(Servico servico, CancellationToken cancellationToken = default)
    {
        await dbContext.Servicos.AddAsync(servico, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);

    public Task<Servico?> ObterAtivoAsync(Guid tenantId, Guid servicoId, CancellationToken cancellationToken = default) =>
        dbContext.Servicos.AsNoTracking()
            .SingleOrDefaultAsync(x => x.TenantId == tenantId && x.Id == servicoId && x.Ativo, cancellationToken);
}
