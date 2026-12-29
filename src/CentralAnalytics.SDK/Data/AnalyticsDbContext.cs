using CentralAnalytics.SDK.Configuration;
using CentralAnalytics.SDK.Data.Entities;
using CentralAnalytics.SDK.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CentralAnalytics.SDK.Data
{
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
        public DbSet<PageEventEntity> PageEvents => Set<PageEventEntity>();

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

            modelBuilder.Entity<PageEventEntity>(entity =>
            {
                entity.ToTable("PageEvents", _schema);
                entity.HasKey(x => x.Id);

                entity.Property(x => x.ApplicationName).HasMaxLength(128).IsRequired();
                entity.Property(x => x.EventType).HasMaxLength(64).IsRequired();
                entity.Property(x => x.ContentType).HasMaxLength(64).IsRequired();
                entity.Property(x => x.ContentId).HasMaxLength(128);
                entity.Property(x => x.Path).HasMaxLength(512).IsRequired();
                entity.Property(x => x.SessionId).HasMaxLength(128);
                entity.Property(x => x.ActorId).HasMaxLength(128);
                entity.Property(x => x.Referrer).HasMaxLength(1024);
                entity.Property(x => x.CorrelationId).HasMaxLength(128);

                entity.HasIndex(x => new { x.ApplicationName, x.ContentType, x.TimestampUtc })
                    .HasDatabaseName("IX_PageEvents_ApplicationName_ContentType_TimestampUtc");

                entity.HasIndex(x => new { x.ContentId, x.EventType, x.TimestampUtc })
                    .HasDatabaseName("IX_PageEvents_ContentId_EventType_TimestampUtc");
            });
        }
    }
}