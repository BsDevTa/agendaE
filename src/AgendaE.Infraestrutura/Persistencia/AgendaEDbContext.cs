using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class AgendaEDbContext(DbContextOptions<AgendaEDbContext> options, ITenantContext tenantContext) : DbContext(options)
{
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<UsuarioTenant> UsuariosTenants => Set<UsuarioTenant>();
    public DbSet<Estabelecimento> Estabelecimentos => Set<Estabelecimento>();
    public DbSet<Unidade> Unidades => Set<Unidade>();
    public DbSet<ModuloTenant> ModulosTenants => Set<ModuloTenant>();
    public DbSet<ModuloEstabelecimento> ModulosEstabelecimentos => Set<ModuloEstabelecimento>();
    public DbSet<Agendamento> Agendamentos => Set<Agendamento>();

    private Guid? TenantAtualId => tenantContext.TenantId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Nome).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Slug).HasMaxLength(100).IsRequired();
            entity.HasIndex(x => x.Slug).IsUnique();
            entity.Property(x => x.FusoHorario).HasMaxLength(80).IsRequired();
            entity.Property(x => x.TipoNegocio).HasConversion<string>().HasMaxLength(40);
        });
        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Email).HasMaxLength(320).IsRequired();
            entity.HasIndex(x => x.Email).IsUnique();
            entity.Property(x => x.Nome).HasMaxLength(180).IsRequired();
            entity.Property(x => x.SenhaHash).HasMaxLength(500);
        });
        modelBuilder.Entity<UsuarioTenant>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.TenantId, x.UsuarioId }).IsUnique();
            entity.Property(x => x.Perfil).HasConversion<string>().HasMaxLength(40);
            entity.HasQueryFilter(x => TenantAtualId.HasValue && x.TenantId == TenantAtualId.Value);
        });
        modelBuilder.Entity<Estabelecimento>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.HasIndex(x => new { x.TenantId, x.Slug }).IsUnique();
            entity.Property(x => x.NomeFantasia).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Slug).HasMaxLength(100).IsRequired();
            entity.HasQueryFilter(x => TenantAtualId.HasValue && x.TenantId == TenantAtualId.Value);
        });
        modelBuilder.Entity<Unidade>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.HasIndex(x => new { x.TenantId, x.EstabelecimentoId, x.Nome }).IsUnique();
            entity.HasOne<Estabelecimento>().WithMany().HasForeignKey(x => new { x.TenantId, x.EstabelecimentoId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.Property(x => x.Nome).HasMaxLength(180).IsRequired();
            entity.Property(x => x.FusoHorario).HasMaxLength(80).IsRequired();
            entity.HasQueryFilter(x => TenantAtualId.HasValue && x.TenantId == TenantAtualId.Value);
        });
        modelBuilder.Entity<ModuloTenant>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.TenantId, x.Modulo }).IsUnique();
            entity.Property(x => x.Modulo).HasConversion<string>().HasMaxLength(40);
            entity.HasQueryFilter(x => TenantAtualId.HasValue && x.TenantId == TenantAtualId.Value);
        });
        modelBuilder.Entity<ModuloEstabelecimento>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.HasIndex(x => new { x.TenantId, x.EstabelecimentoId, x.Modulo }).IsUnique();
            entity.Property(x => x.Modulo).HasConversion<string>().HasMaxLength(40);
            entity.HasOne<Estabelecimento>().WithMany().HasForeignKey(x => new { x.TenantId, x.EstabelecimentoId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => TenantAtualId.HasValue && x.TenantId == TenantAtualId.Value);
        });
        modelBuilder.Entity<Agendamento>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.HasIndex(x => new { x.TenantId, x.UnidadeId, x.ProfissionalId, x.Inicio, x.Fim });
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            entity.HasOne<Unidade>().WithMany().HasForeignKey(x => new { x.TenantId, x.UnidadeId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => TenantAtualId.HasValue && x.TenantId == TenantAtualId.Value);
        });
        base.OnModelCreating(modelBuilder);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ValidarTenant();
        ValidarTenantContexto();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ValidarTenant();
        ValidarTenantContexto();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ValidarTenant()
    {
        var tenantId = tenantContext.TenantId;
        foreach (var entry in ChangeTracker.Entries<ITenantEntity>())
        {
            if (entry.State == EntityState.Added && (tenantId is null || entry.Entity.TenantId != tenantId.Value))
                throw new InvalidOperationException("A entidade deve pertencer ao tenant autenticado.");
            if (entry.State == EntityState.Modified && entry.Property(nameof(ITenantEntity.TenantId)).IsModified)
                throw new InvalidOperationException("TenantId não pode ser alterado.");
            if (entry.State == EntityState.Modified && (tenantId is null || entry.Entity.TenantId != tenantId.Value))
                throw new InvalidOperationException("Não é permitido atualizar dados de outro tenant.");
            if (entry.State == EntityState.Deleted && (tenantId is null || entry.Entity.TenantId != tenantId.Value))
                throw new InvalidOperationException("Não é permitido remover dados de outro tenant.");
        }
    }

    private void ValidarTenantContexto()
    {
        var tenantId = tenantContext.TenantId;
        foreach (var entry in ChangeTracker.Entries<Tenant>())
        {
            if (entry.State == EntityState.Added && tenantId.HasValue && entry.Entity.Id != tenantId.Value)
                throw new InvalidOperationException("Tenant não corresponde ao contexto autenticado.");
        }
        if (tenantId is null && ChangeTracker.Entries().Any(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Contexto de tenant obrigatório para gravar alterações.");
    }
}
