using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class ClienteRepository(AgendaEDbContext db) : IClienteRepository
{
    public async Task<IReadOnlyList<Cliente>> ListarAsync(CancellationToken cancellationToken = default) =>
        await db.Clientes.AsNoTracking().ToListAsync(cancellationToken);

    public Task<Cliente?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Clientes.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<Cliente?> ObterPorUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken = default) =>
        db.Clientes.SingleOrDefaultAsync(x => x.UsuarioId == usuarioId, cancellationToken);

    public async Task AdicionarAsync(Cliente cliente, CancellationToken cancellationToken = default)
    {
        await db.Clientes.AddAsync(cliente, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);
}
