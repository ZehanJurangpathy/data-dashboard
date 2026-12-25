using Data.Dashboard.Domain;
using Microsoft.EntityFrameworkCore;

namespace Data.Dashboard.Repositories;

public sealed class DataDashboardDbContext(DbContextOptions<DataDashboardDbContext> options)
    : DbContext(options)
{
    public DbSet<ApplicationUser> ApplicationUsers => Set<ApplicationUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.HasKey(user => user.Id);
            entity.Property(user => user.DisplayName).HasMaxLength(200).IsRequired();
            entity.Property(user => user.Email).HasMaxLength(320).IsRequired();
            entity.HasIndex(user => user.Email).IsUnique();
        });
    }
}
