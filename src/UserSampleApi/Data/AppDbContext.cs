using CentralAnalytics.SDK.Extensions;
using Microsoft.EntityFrameworkCore;
using UserSampleApi.Models;

namespace UserSampleApi.Data;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<UserEntity> Users => Set<UserEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<UserEntity>(entity =>
        {
            entity.ToTable("Users", "dbo");
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Name).HasMaxLength(150).IsRequired();
            entity.Property(u => u.Email).HasMaxLength(256).IsRequired();
            entity.Property(u => u.Role).HasMaxLength(64).IsRequired();
            entity.HasIndex(u => u.Email).IsUnique();
        });

        // One-line integration: creates OperationLogs, CrudAuditLogs, and PageEvents
        // under the isolated 'analytics' schema when this app runs its EF Core migrations.
        modelBuilder.ApplyCentralAnalyticsModel("analytics");
    }
}
