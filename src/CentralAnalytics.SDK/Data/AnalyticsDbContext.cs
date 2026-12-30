using CentralAnalytics.SDK.Configuration;
using CentralAnalytics.SDK.Data.Entities;
using CentralAnalytics.SDK.Entities;
using CentralAnalytics.SDK.Extensions;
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
    public DbSet<PageEventEntity> PageEvents => Set<PageEventEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyCentralAnalyticsModel(_schema);
    }
}
