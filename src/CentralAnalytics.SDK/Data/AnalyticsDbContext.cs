using CentralAnalytics.SDK.Configuration;
using CentralAnalytics.SDK.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CentralAnalytics.SDK.Data;

public sealed class AnalyticsDbContext : DbContext
{
    private readonly string _schema;

    public AnalyticsDbContext(DbContextOptions<AnalyticsDbContext> options, IOptions<CentralAnalyticsOptions> configOptions)
        : base(options)
    {
        _schema = string.IsNullOrWhiteSpace(configOptions.Value.SchemaName) ? "analytics" : configOptions.Value.SchemaName;
    }

    public DbSet<OperationLogEntity> OperationLogs => Set<OperationLogEntity>();
    public DbSet<CrudAuditLogEntity> CrudAuditLogs => Set<CrudAuditLogEntity>();
    public DbSet<AnalyticsEventEntity> AnalyticsEvents => Set<AnalyticsEventEntity>();
    public DbSet<AnalyticsDailyRollupEntity> AnalyticsDailyRollups => Set<AnalyticsDailyRollupEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OperationLogEntity>(e =>
        {
            e.ToTable("OperationLogs", _schema);
            e.HasKey(x => x.Id);
            e.Property(x => x.ApplicationName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Environment).HasMaxLength(50).IsRequired();
            e.Property(x => x.Level).HasMaxLength(20).IsRequired();
            e.Property(x => x.Category).HasMaxLength(200).IsRequired();
            e.Property(x => x.Source).HasMaxLength(50).IsRequired();
            e.Property(x => x.CorrelationId).HasMaxLength(100);
            e.Property(x => x.RequestPath).HasMaxLength(500);
            e.Property(x => x.UserId).HasMaxLength(100);
            e.HasIndex(x => new { x.ApplicationName, x.TimestampUtc });
            e.HasIndex(x => x.CorrelationId);
        });

        modelBuilder.Entity<CrudAuditLogEntity>(e =>
        {
            e.ToTable("CrudAuditLogs", _schema);
            e.HasKey(x => x.Id);
            e.Property(x => x.ApplicationName).HasMaxLength(100).IsRequired();
            e.Property(x => x.EntityName).HasMaxLength(150).IsRequired();
            e.Property(x => x.Operation).HasMaxLength(20).IsRequired();
            e.Property(x => x.RecordId).HasMaxLength(100);
            e.Property(x => x.ActorId).HasMaxLength(100);
            e.Property(x => x.CorrelationId).HasMaxLength(100);
            e.HasIndex(x => new { x.ApplicationName, x.EntityName, x.TimestampUtc });
        });

        modelBuilder.Entity<AnalyticsEventEntity>(e =>
        {
            e.ToTable("AnalyticsEvents", _schema);
            e.HasKey(x => x.Id);
            e.Property(x => x.ApplicationName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Environment).HasMaxLength(50).IsRequired();
            e.Property(x => x.EventName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Category).HasMaxLength(100).IsRequired();
            e.Property(x => x.EntityType).HasMaxLength(100);
            e.Property(x => x.EntityId).HasMaxLength(100);
            e.Property(x => x.Path).HasMaxLength(500);
            e.Property(x => x.HttpMethod).HasMaxLength(16);
            e.Property(x => x.Referrer).HasMaxLength(500);
            e.Property(x => x.UserId).HasMaxLength(100);
            e.Property(x => x.SessionId).HasMaxLength(100);
            e.Property(x => x.CorrelationId).HasMaxLength(100);
            e.Property(x => x.NumericValue).HasColumnType("decimal(18,4)");
            e.Property(x => x.Currency).HasMaxLength(10);
            e.HasIndex(x => new { x.ApplicationName, x.TimestampUtc });
            e.HasIndex(x => new { x.ApplicationName, x.EventName, x.TimestampUtc });
            e.HasIndex(x => new { x.EntityType, x.EntityId });
        });

        modelBuilder.Entity<AnalyticsDailyRollupEntity>(e =>
        {
            e.ToTable("AnalyticsDailyRollups", _schema);
            e.HasKey(x => x.Id);
            e.Property(x => x.ApplicationName).HasMaxLength(100).IsRequired();
            e.Property(x => x.EventName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Category).HasMaxLength(100).IsRequired();
            e.Property(x => x.TotalNumericValue).HasColumnType("decimal(18,4)");
            e.HasIndex(x => new { x.ApplicationName, x.DateUtc, x.EventName, x.Category }).IsUnique();
        });
    }
}
