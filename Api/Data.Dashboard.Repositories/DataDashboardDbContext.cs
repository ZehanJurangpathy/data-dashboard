using Data.Dashboard.Domain;
using Microsoft.EntityFrameworkCore;

namespace Data.Dashboard.Repositories;

public sealed class DataDashboardDbContext(DbContextOptions<DataDashboardDbContext> options)
    : DbContext(options)
{
    public DbSet<ApplicationUser> ApplicationUsers => Set<ApplicationUser>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<SqlServerConnection> SqlServerConnections => Set<SqlServerConnection>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<SavedQuery> SavedQueries => Set<SavedQuery>();
    public DbSet<Domain.Dashboard> Dashboards => Set<Domain.Dashboard>();
    public DbSet<DashboardComponent> DashboardComponents => Set<DashboardComponent>();
    public DbSet<DashboardShare> DashboardShares => Set<DashboardShare>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.HasKey(user => user.Id);
            entity.Property(user => user.DisplayName).HasMaxLength(200).IsRequired();
            entity.Property(user => user.Email).HasMaxLength(320).IsRequired();
            entity.Property(user => user.PasswordHash).HasMaxLength(512).IsRequired();
            entity.Property(user => user.PasswordResetTokenHash).HasMaxLength(64);
            entity.HasIndex(user => user.Email).IsUnique();
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(token => token.Id);
            entity.Property(token => token.TokenHash).HasMaxLength(64).IsRequired();
            entity.Property(token => token.ReplacedByTokenHash).HasMaxLength(64);
            entity.HasIndex(token => token.TokenHash).IsUnique();
            entity.HasIndex(token => token.UserId);
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(token => token.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SqlServerConnection>(entity =>
        {
            entity.HasKey(connection => connection.Id);
            entity.Property(connection => connection.Name).HasMaxLength(200).IsRequired();
            entity.Property(connection => connection.Server).HasMaxLength(512).IsRequired();
            entity.Property(connection => connection.Database).HasMaxLength(128).IsRequired();
            entity.Property(connection => connection.UserName).HasMaxLength(256);
            entity.Property(connection => connection.EncryptedConnectionString).IsRequired();
            entity.HasIndex(connection => connection.Name).IsUnique();
        });

        modelBuilder.Entity<AuditEvent>(entity =>
        {
            entity.HasKey(auditEvent => auditEvent.Id);
            entity.Property(auditEvent => auditEvent.Actor).HasMaxLength(320);
            entity.Property(auditEvent => auditEvent.Action).HasMaxLength(100).IsRequired();
            entity.Property(auditEvent => auditEvent.TargetType).HasMaxLength(100);
            entity.Property(auditEvent => auditEvent.TargetId).HasMaxLength(200);
            entity.Property(auditEvent => auditEvent.Outcome).HasMaxLength(32).IsRequired();
            entity.Property(auditEvent => auditEvent.MetadataJson).HasMaxLength(2000);
            entity.Property(auditEvent => auditEvent.SourceIpAddress).HasMaxLength(64);
            entity.Property(auditEvent => auditEvent.CorrelationId).HasMaxLength(128);
            entity.HasIndex(auditEvent => auditEvent.OccurredAtUtc);
            entity.HasIndex(auditEvent => new { auditEvent.Action, auditEvent.OccurredAtUtc });
        });

        modelBuilder.Entity<SavedQuery>(entity =>
        {
            entity.HasKey(query => query.Id);
            entity.Property(query => query.Name).HasMaxLength(200).IsRequired();
            entity.Property(query => query.DefinitionJson).IsRequired();
            entity.HasIndex(query => query.ConnectionId);
            entity.HasIndex(query => new { query.CreatedByUserId, query.UpdatedAtUtc });
        });

        modelBuilder.Entity<Domain.Dashboard>(entity =>
        {
            entity.HasKey(dashboard => dashboard.Id);
            entity.Property(dashboard => dashboard.Name).HasMaxLength(200).IsRequired();
            entity.HasIndex(dashboard => dashboard.OwnerUserId);
        });

        modelBuilder.Entity<DashboardComponent>(entity =>
        {
            entity.HasKey(component => component.Id);
            entity.Property(component => component.Title).HasMaxLength(200).IsRequired();
            entity.Property(component => component.ConfigurationJson).IsRequired();
            entity.HasIndex(component => component.DashboardId);
            entity.HasIndex(component => component.SavedQueryId);
            entity.HasOne<Domain.Dashboard>()
                .WithMany(dashboard => dashboard.Components)
                .HasForeignKey(component => component.DashboardId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DashboardShare>(entity =>
        {
            entity.HasKey(share => new { share.DashboardId, share.UserId });
            entity.HasIndex(share => share.UserId);
            entity.HasOne<Domain.Dashboard>()
                .WithMany(dashboard => dashboard.Shares)
                .HasForeignKey(share => share.DashboardId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
