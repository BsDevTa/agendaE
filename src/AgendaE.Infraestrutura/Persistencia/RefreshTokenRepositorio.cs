using System.Data;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class RefreshTokenRepositorio(AgendaEDbContext db) : IRefreshTokenRepositorio
{
    public async Task SalvarAsync(Guid usuarioId, Guid tenantId, Guid sessaoId, string tokenHash, DateTimeOffset expiraEm, CancellationToken cancellationToken = default)
    {
        db.RefreshTokens.Add(new RefreshToken(usuarioId, tenantId, sessaoId, tokenHash, expiraEm));
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<(Usuario Usuario, UsuarioTenant Vinculo, Guid SessaoId)?> ObterSessaoValidaAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        var agora = DateTimeOffset.UtcNow;
        var query = from token in db.RefreshTokens.IgnoreQueryFilters().AsNoTracking()
                    join usuario in db.Usuarios on token.UsuarioId equals usuario.Id
                    join vinculo in db.UsuariosTenants.IgnoreQueryFilters() on new { token.TenantId, token.UsuarioId } equals new { vinculo.TenantId, vinculo.UsuarioId }
                    join tenant in db.Tenants on token.TenantId equals tenant.Id
                    where token.TokenHash == tokenHash && token.ExpiraEm > agora && token.ConsumidoEm == null && token.RevogadoEm == null
                        && usuario.Ativo && vinculo.Ativo && tenant.Ativo
                    select new { Usuario = usuario, Vinculo = vinculo, token.SessaoId };
        var resultado = await query.SingleOrDefaultAsync(cancellationToken);
        return resultado is null ? null : (resultado.Usuario, resultado.Vinculo, resultado.SessaoId);
    }

    public async Task<bool> RotacionarAsync(string tokenHashAtual, string novoTokenHash, DateTimeOffset novaExpiracao, CancellationToken cancellationToken = default)
    {
        await using var transacao = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var agora = DateTimeOffset.UtcNow;
        var encontrados = await db.RefreshTokens
            .FromSqlInterpolated($"SELECT * FROM RefreshTokens WHERE TokenHash = {tokenHashAtual} FOR UPDATE")
            .IgnoreQueryFilters()
            .ToListAsync(cancellationToken);
        var atual = encontrados.SingleOrDefault();
        if (atual is null || atual.ExpiraEm <= agora || atual.ConsumidoEm.HasValue || atual.RevogadoEm.HasValue)
        {
            await transacao.RollbackAsync(cancellationToken);
            return false;
        }

        var contaAtiva = await (from usuario in db.Usuarios.AsNoTracking()
                                join vinculo in db.UsuariosTenants.IgnoreQueryFilters().AsNoTracking() on usuario.Id equals vinculo.UsuarioId
                                join tenant in db.Tenants.AsNoTracking() on vinculo.TenantId equals tenant.Id
                                where usuario.Id == atual.UsuarioId && usuario.Ativo && vinculo.TenantId == atual.TenantId
                                    && vinculo.Ativo && tenant.Ativo
                                select usuario.Id).AnyAsync(cancellationToken);
        if (!contaAtiva)
        {
            await transacao.RollbackAsync(cancellationToken);
            return false;
        }

        atual.Consumir(agora);
        db.RefreshTokens.Add(new RefreshToken(atual.UsuarioId, atual.TenantId, atual.SessaoId, novoTokenHash, novaExpiracao));
        await db.SaveChangesAsync(cancellationToken);
        await transacao.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> RevogarSessaoAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        await using var transacao = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var sessao = await db.RefreshTokens.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.TokenHash == tokenHash)
            .Select(x => new { x.SessaoId, x.TenantId, x.UsuarioId })
            .SingleOrDefaultAsync(cancellationToken);
        if (sessao is null)
        {
            await transacao.RollbackAsync(cancellationToken);
            return false;
        }

        await db.RefreshTokens.IgnoreQueryFilters().Where(x => x.SessaoId == sessao.SessaoId
                && x.TenantId == sessao.TenantId && x.UsuarioId == sessao.UsuarioId && x.RevogadoEm == null)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.RevogadoEm, DateTimeOffset.UtcNow), cancellationToken);
        await transacao.CommitAsync(cancellationToken);
        return true;
    }

    public Task<bool> SessaoAtivaAsync(Guid sessaoId, Guid usuarioId, Guid tenantId, CancellationToken cancellationToken = default)
    {
        var agora = DateTimeOffset.UtcNow;
        var query = from token in db.RefreshTokens.IgnoreQueryFilters().AsNoTracking()
                    join usuario in db.Usuarios.AsNoTracking() on token.UsuarioId equals usuario.Id
                    join vinculo in db.UsuariosTenants.IgnoreQueryFilters().AsNoTracking()
                        on new { token.TenantId, token.UsuarioId } equals new { vinculo.TenantId, vinculo.UsuarioId }
                    join tenant in db.Tenants.AsNoTracking() on token.TenantId equals tenant.Id
                    where token.SessaoId == sessaoId && token.UsuarioId == usuarioId && token.TenantId == tenantId
                        && token.ConsumidoEm == null && token.RevogadoEm == null && token.ExpiraEm > agora
                        && usuario.Ativo && vinculo.Ativo && tenant.Ativo
                    select token.Id;
        return query.AnyAsync(cancellationToken);
    }
}
