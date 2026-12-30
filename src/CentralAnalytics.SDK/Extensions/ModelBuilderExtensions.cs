using CentralAnalytics.SDK.Data.Entities;
using CentralAnalytics.SDK.Entities;
using Microsoft.EntityFrameworkCore;

namespace CentralAnalytics.SDK.Extensions;

public static class ModelBuilderExtensions
{
    /// <summary>
    /// Registers all CentralAnalytics.SDK tables (OperationLogs, CrudAuditLogs, PageEvents)
    /// into a host application's DbContext under an isolated schema so the host app's own
    /// EF Core migrations create and manage the analytics tables in the same database.
    /// </summary>
    public static ModelBuilder ApplyCentralAnalyticsModel(
        this ModelBuilder modelBuilder,
        string schemaName = "analytics")
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        var schema = string.IsNullOrWhiteSpace(schemaName) ? "analytics" : schemaName.Trim();

        modelBuilder.Entity<OperationLogEntity>(e =>
        {
            e.ToTable("OperationLogs", schema);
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
            e.ToTable("CrudAuditLogs", schema);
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
            entity.ToTable("PageEvents", schema);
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

        return modelBuilder;
    }
}
