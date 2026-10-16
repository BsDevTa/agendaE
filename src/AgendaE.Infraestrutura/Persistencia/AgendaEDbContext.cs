using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace AgendaE.Infraestrutura.Persistencia;

public sealed class AgendaEDbContext(DbContextOptions<AgendaEDbContext> options, ITenantContext tenantContext) : DbContext(options)
{
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<UsuarioTenant> UsuariosTenants => Set<UsuarioTenant>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<ConviteCliente> ConvitesClientes => Set<ConviteCliente>();
    public DbSet<Estabelecimento> Estabelecimentos => Set<Estabelecimento>();
    public DbSet<Unidade> Unidades => Set<Unidade>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Profissional> Profissionais => Set<Profissional>();
    public DbSet<ProfissionalUnidade> ProfissionaisUnidades => Set<ProfissionalUnidade>();
    public DbSet<Servico> Servicos => Set<Servico>();
    public DbSet<HorarioFuncionamentoUnidade> HorariosFuncionamentoUnidade => Set<HorarioFuncionamentoUnidade>();
    public DbSet<DisponibilidadeProfissional> DisponibilidadesProfissionais => Set<DisponibilidadeProfissional>();
    public DbSet<BloqueioAgenda> BloqueiosAgenda => Set<BloqueioAgenda>();
    public DbSet<IndisponibilidadeProfissional> IndisponibilidadesProfissionais => Set<IndisponibilidadeProfissional>();
    public DbSet<ExcecaoHorarioUnidade> ExcecoesHorarioUnidade => Set<ExcecaoHorarioUnidade>();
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
            entity.Property(x => x.IntervaloAgendamentoMinutos).HasDefaultValue(15).IsRequired();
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
            entity.HasAlternateKey(x => new { x.TenantId, x.UsuarioId });
            entity.Property(x => x.Perfil).HasConversion<string>().HasMaxLength(40);
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => TenantAtualId.HasValue && x.TenantId == TenantAtualId.Value);
        });
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.HasIndex(x => new { x.SessaoId, x.ConsumidoEm, x.RevogadoEm });
            entity.HasIndex(x => new { x.TenantId, x.UsuarioId });
            entity.HasQueryFilter(x => TenantAtualId.HasValue && x.TenantId == TenantAtualId.Value);
            entity.HasOne<UsuarioTenant>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.UsuarioId })
                .HasPrincipalKey(x => new { x.TenantId, x.UsuarioId }).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ConviteCliente>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.Property(x => x.EmailConvidado).HasMaxLength(320).IsRequired();
            entity.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.HasIndex(x => new { x.TenantId, x.ClienteId, x.RevogadoEm, x.UsadoEm });
            entity.HasQueryFilter(x => TenantAtualId.HasValue && x.TenantId == TenantAtualId.Value);
            entity.HasOne<Cliente>().WithMany().HasForeignKey(x => new { x.TenantId, x.ClienteId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UsuarioTenant>().WithMany().HasForeignKey(x => new { x.TenantId, x.CriadoPorUsuarioId })
                .HasPrincipalKey(x => new { x.TenantId, x.UsuarioId }).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Estabelecimento>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.HasIndex(x => new { x.TenantId, x.Slug }).IsUnique();
            entity.Property(x => x.NomeFantasia).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Slug).HasMaxLength(100).IsRequired();
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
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
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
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
        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.HasIndex(x => new { x.TenantId, x.UsuarioId }).IsUnique();
            entity.Property(x => x.Nome).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(320);
            entity.Property(x => x.Telefone).HasMaxLength(40);
            entity.Property(x => x.Documento).HasMaxLength(40);
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UsuarioTenant>().WithMany().HasForeignKey(x => new { x.TenantId, x.UsuarioId })
                .HasPrincipalKey(x => new { x.TenantId, x.UsuarioId }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => TenantAtualId.HasValue && x.TenantId == TenantAtualId.Value);
        });
        modelBuilder.Entity<Servico>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.Property(x => x.Nome).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Descricao).HasMaxLength(1000);
            entity.Property(x => x.Preco).HasPrecision(10, 2);
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => TenantAtualId.HasValue && x.TenantId == TenantAtualId.Value);
        });
        modelBuilder.Entity<Profissional>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.Property(x => x.Nome).HasMaxLength(180).IsRequired();
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.UsuarioTenant).WithMany()
                .HasForeignKey(x => new { x.TenantId, x.UsuarioId })
                .HasPrincipalKey(x => new { x.TenantId, x.UsuarioId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => TenantAtualId.HasValue && x.TenantId == TenantAtualId.Value);
        });
        modelBuilder.Entity<ProfissionalUnidade>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasAlternateKey(x => new { x.TenantId, x.ProfissionalId, x.UnidadeId });
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Profissional>().WithMany().HasForeignKey(x => new { x.TenantId, x.ProfissionalId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Unidade>().WithMany().HasForeignKey(x => new { x.TenantId, x.UnidadeId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => TenantAtualId.HasValue && x.TenantId == TenantAtualId.Value);
        });
        modelBuilder.Entity<HorarioFuncionamentoUnidade>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.HasIndex(x => new { x.TenantId, x.UnidadeId, x.DiaSemana, x.Ativo });
            entity.Property(x => x.Inicio).HasConversion(new ValueConverter<TimeOnly, TimeSpan>(
                value => value.ToTimeSpan(), value => TimeOnly.FromTimeSpan(value)));
            entity.Property(x => x.Fim).HasConversion(new ValueConverter<TimeOnly, TimeSpan>(
                value => value.ToTimeSpan(), value => TimeOnly.FromTimeSpan(value)));
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Unidade>().WithMany().HasForeignKey(x => new { x.TenantId, x.UnidadeId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => TenantAtualId.HasValue && x.TenantId == TenantAtualId.Value);
        });
        modelBuilder.Entity<DisponibilidadeProfissional>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.HasIndex(x => new { x.TenantId, x.ProfissionalId, x.UnidadeId, x.DiaSemana, x.Ativo });
            entity.Property(x => x.Inicio).HasConversion(new ValueConverter<TimeOnly, TimeSpan>(
                value => value.ToTimeSpan(), value => TimeOnly.FromTimeSpan(value)));
            entity.Property(x => x.Fim).HasConversion(new ValueConverter<TimeOnly, TimeSpan>(
                value => value.ToTimeSpan(), value => TimeOnly.FromTimeSpan(value)));
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Profissional>().WithMany().HasForeignKey(x => new { x.TenantId, x.ProfissionalId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Unidade>().WithMany().HasForeignKey(x => new { x.TenantId, x.UnidadeId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ProfissionalUnidade>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.ProfissionalId, x.UnidadeId })
                .HasPrincipalKey(x => new { x.TenantId, x.ProfissionalId, x.UnidadeId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => TenantAtualId.HasValue && x.TenantId == TenantAtualId.Value);
        });
        modelBuilder.Entity<BloqueioAgenda>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.HasIndex(x => new { x.TenantId, x.UnidadeId, x.Inicio, x.Fim, x.Ativo });
            entity.Property(x => x.Descricao).HasMaxLength(500);
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Unidade>().WithMany().HasForeignKey(x => new { x.TenantId, x.UnidadeId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Profissional>().WithMany().HasForeignKey(x => new { x.TenantId, x.ProfissionalId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => TenantAtualId.HasValue && x.TenantId == TenantAtualId.Value);
        });
        modelBuilder.Entity<IndisponibilidadeProfissional>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.HasIndex(x => new { x.TenantId, x.ProfissionalId, x.Inicio, x.Fim, x.Ativo });
            entity.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.Descricao).HasMaxLength(500);
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Profissional>().WithMany().HasForeignKey(x => new { x.TenantId, x.ProfissionalId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => TenantAtualId.HasValue && x.TenantId == TenantAtualId.Value);
        });
        modelBuilder.Entity<ExcecaoHorarioUnidade>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.HasIndex(x => new { x.TenantId, x.UnidadeId, x.Data, x.Ativo });
            entity.Property(x => x.Inicio).HasConversion(new ValueConverter<TimeOnly?, TimeSpan?>(
                value => value.HasValue ? value.Value.ToTimeSpan() : null,
                value => value.HasValue ? TimeOnly.FromTimeSpan(value.Value) : null));
            entity.Property(x => x.Fim).HasConversion(new ValueConverter<TimeOnly?, TimeSpan?>(
                value => value.HasValue ? value.Value.ToTimeSpan() : null,
                value => value.HasValue ? TimeOnly.FromTimeSpan(value.Value) : null));
            entity.Property(x => x.Descricao).HasMaxLength(500);
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Unidade>().WithMany().HasForeignKey(x => new { x.TenantId, x.UnidadeId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => TenantAtualId.HasValue && x.TenantId == TenantAtualId.Value);
        });
        modelBuilder.Entity<Agendamento>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.HasIndex(x => new { x.TenantId, x.UnidadeId, x.ProfissionalId, x.Inicio, x.Fim });
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            entity.HasOne(x => x.Unidade).WithMany().HasForeignKey(x => new { x.TenantId, x.UnidadeId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Cliente).WithMany().HasForeignKey(x => new { x.TenantId, x.ClienteId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Profissional).WithMany().HasForeignKey(x => new { x.TenantId, x.ProfissionalId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Servico).WithMany().HasForeignKey(x => new { x.TenantId, x.ServicoId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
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

    internal Task<int> SaveChangesParaAceitacaoConviteClienteAsync(Guid tenantAutorizadoId, CancellationToken cancellationToken = default)
    {
        if (tenantAutorizadoId == Guid.Empty)
            throw new InvalidOperationException("Tenant do convite inválido.");

        foreach (var entry in ChangeTracker.Entries().Where(x => x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted))
        {
            if (entry.Entity is Usuario && entry.State == EntityState.Added)
                continue;

            var tipoPermitido = entry.Entity is Cliente or UsuarioTenant or ConviteCliente;
            if (!tipoPermitido || entry.Entity is not ITenantEntity entidade ||
                entry.State == EntityState.Deleted ||
                entidade.TenantId != tenantAutorizadoId ||
                (entry.State == EntityState.Modified && entry.Property(nameof(ITenantEntity.TenantId)).IsModified))
                throw new InvalidOperationException("A aceitação do convite tentou alterar dados fora do tenant autorizado.");
        }

        return base.SaveChangesAsync(acceptAllChangesOnSuccess: true, cancellationToken);
    }

    private void ValidarTenant()
    {
        var tenantId = tenantContext.TenantId;
        foreach (var entry in ChangeTracker.Entries<ITenantEntity>())
        {
            var refreshToken = entry.Entity is RefreshToken;
            if (entry.State == EntityState.Added && !refreshToken && (tenantId is null || entry.Entity.TenantId != tenantId.Value))
                throw new InvalidOperationException("A entidade deve pertencer ao tenant autenticado.");
            if (entry.State == EntityState.Modified && entry.Property(nameof(ITenantEntity.TenantId)).IsModified)
                throw new InvalidOperationException("TenantId não pode ser alterado.");
            if (entry.State == EntityState.Modified && !refreshToken && (tenantId is null || entry.Entity.TenantId != tenantId.Value))
                throw new InvalidOperationException("Não é permitido atualizar dados de outro tenant.");
            if (entry.State == EntityState.Deleted && !refreshToken && (tenantId is null || entry.Entity.TenantId != tenantId.Value))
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
        var alteracoes = ChangeTracker.Entries()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToArray();
        if (tenantId is null && alteracoes.Any(entry => entry.Entity is not RefreshToken))
            throw new InvalidOperationException("Contexto de tenant obrigatório para gravar alterações.");
    }
}
