using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using AgendaE.Dominio.Enums;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class ConviteClienteRepositorio(AgendaEDbContext db) : IConviteClienteRepositorio
{
    public async Task<bool> CriarAsync(Guid clienteId, Guid tenantId, Guid criadoPorUsuarioId, string tokenHash, DateTimeOffset expiraEm, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var clientes = await db.Clientes
            .FromSqlInterpolated($"SELECT * FROM Clientes WHERE Id = {clienteId} AND TenantId = {tenantId} FOR UPDATE")
            .IgnoreQueryFilters()
            .ToListAsync(cancellationToken);
        var cliente = clientes.SingleOrDefault();
        if (cliente is null || !cliente.Ativo || string.IsNullOrWhiteSpace(cliente.Email) || cliente.UsuarioId.HasValue)
            return false;

        var agora = DateTimeOffset.UtcNow;
        var existentes = await db.ConvitesClientes.IgnoreQueryFilters()
            .Where(x => x.TenantId == tenantId && x.ClienteId == clienteId && x.RevogadoEm == null && x.UsadoEm == null)
            .ToListAsync(cancellationToken);
        foreach (var existente in existentes) existente.Revogar(agora);

        db.ConvitesClientes.Add(new ConviteCliente(tenantId, clienteId, criadoPorUsuarioId, cliente.Email, tokenHash, expiraEm));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }
    }

    public async Task<bool> AceitarAsync(string tokenHash, Guid? usuarioAutenticadoId, string? senhaHashNovoUsuario, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var localizador = await db.ConvitesClientes.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.TokenHash == tokenHash)
            .Select(x => new { x.TenantId, x.ClienteId })
            .SingleOrDefaultAsync(cancellationToken);
        if (localizador is null) return false;

        var clientes = await db.Clientes
            .FromSqlInterpolated($"SELECT * FROM Clientes WHERE Id = {localizador.ClienteId} AND TenantId = {localizador.TenantId} FOR UPDATE")
            .IgnoreQueryFilters()
            .ToListAsync(cancellationToken);
        var cliente = clientes.SingleOrDefault();
        if (cliente is null) return false;

        var convites = await db.ConvitesClientes
            .FromSqlInterpolated($"SELECT * FROM ConvitesClientes WHERE TokenHash = {tokenHash} FOR UPDATE")
            .IgnoreQueryFilters()
            .ToListAsync(cancellationToken);
        var convite = convites.SingleOrDefault();
        var agora = DateTimeOffset.UtcNow;
        if (convite is null || convite.ClienteId != localizador.ClienteId || convite.TenantId != localizador.TenantId || !convite.EstaValido(agora)) return false;

        var tenantAtivo = await db.Tenants.AnyAsync(x => x.Id == convite.TenantId && x.Ativo, cancellationToken);
        if (cliente is null || !cliente.Ativo || cliente.UsuarioId.HasValue || !tenantAtivo ||
            !string.Equals(cliente.Email, convite.EmailConvidado, StringComparison.OrdinalIgnoreCase))
            return false;

        var email = convite.EmailConvidado.Trim().ToLowerInvariant();
        var usuario = await db.Usuarios.SingleOrDefaultAsync(x => x.Email == email, cancellationToken);
        if (usuario is null)
        {
            if (usuarioAutenticadoId.HasValue || string.IsNullOrWhiteSpace(senhaHashNovoUsuario)) return false;
            usuario = new Usuario(email, cliente.Nome);
            usuario.DefinirSenhaHash(senhaHashNovoUsuario);
            db.Usuarios.Add(usuario);
        }
        else if (!usuario.Ativo || usuarioAutenticadoId != usuario.Id)
        {
            return false;
        }

        var vinculo = await db.UsuariosTenants.IgnoreQueryFilters()
            .SingleOrDefaultAsync(x => x.TenantId == convite.TenantId && x.UsuarioId == usuario.Id, cancellationToken);
        if (vinculo is not null && !vinculo.Ativo) return false;
        if (vinculo is not null && vinculo.Perfil != PerfilSistema.Cliente) return false;
        if (await db.Clientes.IgnoreQueryFilters().AnyAsync(
                x => x.TenantId == convite.TenantId && x.UsuarioId == usuario.Id && x.Id != cliente.Id,
                cancellationToken))
            return false;
        if (vinculo is null)
            db.UsuariosTenants.Add(new UsuarioTenant(convite.TenantId, usuario.Id, PerfilSistema.Cliente));

        cliente.VincularUsuario(usuario.Id);
        convite.MarcarUsado(agora);
        try
        {
            await db.SaveChangesParaAceitacaoConviteClienteAsync(convite.TenantId, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }
    }
}
