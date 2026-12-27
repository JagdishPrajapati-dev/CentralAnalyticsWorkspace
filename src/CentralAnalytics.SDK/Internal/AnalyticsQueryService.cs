using CentralAnalytics.SDK.Abstractions;
using CentralAnalytics.SDK.Data;
using CentralAnalytics.SDK.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace CentralAnalytics.SDK.Internal;

internal sealed class AnalyticsQueryService : IAnalyticsQueryService
{
    private readonly AnalyticsDbContext _db;

    public AnalyticsQueryService(AnalyticsDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<OperationLogEntity>> GetOperationLogsAsync(
        LogQueryFilter filter,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 200);

        var query = _db.OperationLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.ApplicationName))
            query = query.Where(x => x.ApplicationName == filter.ApplicationName);

        if (!string.IsNullOrWhiteSpace(filter.Level))
            query = query.Where(x => x.Level == filter.Level);

        if (!string.IsNullOrWhiteSpace(filter.CorrelationId))
            query = query.Where(x => x.CorrelationId == filter.CorrelationId);

        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(x => x.Message.Contains(filter.Search) || x.Category.Contains(filter.Search));

        if (filter.FromUtc.HasValue)
            query = query.Where(x => x.TimestampUtc >= filter.FromUtc.Value);

        if (filter.ToUtc.HasValue)
            query = query.Where(x => x.TimestampUtc <= filter.ToUtc.Value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.TimestampUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<OperationLogEntity>(items, total, page, pageSize);
    }

    public async Task<PagedResult<CrudAuditLogEntity>> GetCrudAuditLogsAsync(
        CrudAuditQueryFilter filter,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 200);

        var query = _db.CrudAuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.ApplicationName))
            query = query.Where(x => x.ApplicationName == filter.ApplicationName);

        if (!string.IsNullOrWhiteSpace(filter.EntityName))
            query = query.Where(x => x.EntityName == filter.EntityName);

        if (!string.IsNullOrWhiteSpace(filter.Operation))
            query = query.Where(x => x.Operation == filter.Operation);

        if (!string.IsNullOrWhiteSpace(filter.RecordId))
            query = query.Where(x => x.RecordId == filter.RecordId);

        if (!string.IsNullOrWhiteSpace(filter.ActorId))
            query = query.Where(x => x.ActorId == filter.ActorId);

        if (!string.IsNullOrWhiteSpace(filter.CorrelationId))
            query = query.Where(x => x.CorrelationId == filter.CorrelationId);

        if (filter.FromUtc.HasValue)
            query = query.Where(x => x.TimestampUtc >= filter.FromUtc.Value);

        if (filter.ToUtc.HasValue)
            query = query.Where(x => x.TimestampUtc <= filter.ToUtc.Value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.TimestampUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<CrudAuditLogEntity>(items, total, page, pageSize);
    }

    public async Task<PagedResult<AnalyticsEventEntity>> GetAnalyticsEventsAsync(
        AnalyticsEventQueryFilter filter,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 200);

        var query = _db.AnalyticsEvents.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.ApplicationName))
            query = query.Where(x => x.ApplicationName == filter.ApplicationName);

        if (!string.IsNullOrWhiteSpace(filter.EventName))
            query = query.Where(x => x.EventName == filter.EventName);

        if (!string.IsNullOrWhiteSpace(filter.Category))
            query = query.Where(x => x.Category == filter.Category);

        if (!string.IsNullOrWhiteSpace(filter.EntityType))
            query = query.Where(x => x.EntityType == filter.EntityType);

        if (!string.IsNullOrWhiteSpace(filter.EntityId))
            query = query.Where(x => x.EntityId == filter.EntityId);

        if (!string.IsNullOrWhiteSpace(filter.UserId))
            query = query.Where(x => x.UserId == filter.UserId);

        if (!string.IsNullOrWhiteSpace(filter.SessionId))
            query = query.Where(x => x.SessionId == filter.SessionId);

        if (!string.IsNullOrWhiteSpace(filter.CorrelationId))
            query = query.Where(x => x.CorrelationId == filter.CorrelationId);

        if (filter.FromUtc.HasValue)
            query = query.Where(x => x.TimestampUtc >= filter.FromUtc.Value);

        if (filter.ToUtc.HasValue)
            query = query.Where(x => x.TimestampUtc <= filter.ToUtc.Value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.TimestampUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<AnalyticsEventEntity>(items, total, page, pageSize);
    }

    public async Task<PagedResult<AnalyticsDailyRollupEntity>> GetDailyRollupsAsync(
        RollupQueryFilter filter,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 200);

        var query = _db.AnalyticsDailyRollups.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.ApplicationName))
            query = query.Where(x => x.ApplicationName == filter.ApplicationName);

        if (!string.IsNullOrWhiteSpace(filter.EventName))
            query = query.Where(x => x.EventName == filter.EventName);

        if (!string.IsNullOrWhiteSpace(filter.Category))
            query = query.Where(x => x.Category == filter.Category);

        if (filter.FromDateUtc.HasValue)
            query = query.Where(x => x.DateUtc >= filter.FromDateUtc.Value.Date);

        if (filter.ToDateUtc.HasValue)
            query = query.Where(x => x.DateUtc <= filter.ToDateUtc.Value.Date);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.DateUtc)
            .ThenByDescending(x => x.EventCount)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<AnalyticsDailyRollupEntity>(items, total, page, pageSize);
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(
        SummaryQueryFilter filter,
        CancellationToken cancellationToken = default)
    {
        var topCount = Math.Clamp(filter.TopCount, 1, 50);

        var logs = _db.OperationLogs.AsNoTracking().AsQueryable();
        var audits = _db.CrudAuditLogs.AsNoTracking().AsQueryable();
        var events = _db.AnalyticsEvents.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.ApplicationName))
        {
            logs = logs.Where(x => x.ApplicationName == filter.ApplicationName);
            audits = audits.Where(x => x.ApplicationName == filter.ApplicationName);
            events = events.Where(x => x.ApplicationName == filter.ApplicationName);
        }

        if (filter.FromUtc.HasValue)
        {
            logs = logs.Where(x => x.TimestampUtc >= filter.FromUtc.Value);
            audits = audits.Where(x => x.TimestampUtc >= filter.FromUtc.Value);
            events = events.Where(x => x.TimestampUtc >= filter.FromUtc.Value);
        }

        if (filter.ToUtc.HasValue)
        {
            logs = logs.Where(x => x.TimestampUtc <= filter.ToUtc.Value);
            audits = audits.Where(x => x.TimestampUtc <= filter.ToUtc.Value);
            events = events.Where(x => x.TimestampUtc <= filter.ToUtc.Value);
        }

        var totalLogs = await logs.LongCountAsync(cancellationToken);
        var totalErrorLogs = await logs.LongCountAsync(x => x.Level == "Error" || x.Level == "Critical", cancellationToken);
        var totalAudits = await audits.LongCountAsync(cancellationToken);
        var totalEvents = await events.LongCountAsync(cancellationToken);
        var uniqueUsers = await events.Where(x => x.UserId != null).Select(x => x.UserId).Distinct().LongCountAsync(cancellationToken);
        var uniqueSessions = await events.Where(x => x.SessionId != null).Select(x => x.SessionId).Distinct().LongCountAsync(cancellationToken);
        var totalValue = await events.SumAsync(x => x.NumericValue ?? 0m, cancellationToken);
        var avgDuration = totalEvents > 0
            ? await events.AverageAsync(x => x.DurationMs ?? 0d, cancellationToken)
            : 0d;

        var topEvents = await events
            .GroupBy(x => x.EventName)
            .Select(g => new TopItemMetric(g.Key, g.LongCount(), g.Sum(e => e.NumericValue ?? 0m)))
            .OrderByDescending(x => x.Count)
            .Take(topCount)
            .ToListAsync(cancellationToken);

        var topPaths = await events
            .Where(x => x.Path != null)
            .GroupBy(x => x.Path!)
            .Select(g => new TopItemMetric(g.Key, g.LongCount(), g.Sum(e => e.NumericValue ?? 0m)))
            .OrderByDescending(x => x.Count)
            .Take(topCount)
            .ToListAsync(cancellationToken);

        return new DashboardSummaryDto(
            totalLogs,
            totalErrorLogs,
            totalAudits,
            totalEvents,
            uniqueUsers,
            uniqueSessions,
            totalValue,
            avgDuration,
            topEvents,
            topPaths);
    }

    public async Task<IReadOnlyList<TimeSeriesPointDto>> GetTimeSeriesAsync(
        SummaryQueryFilter filter,
        string? eventName = null,
        CancellationToken cancellationToken = default)
    {
        var events = _db.AnalyticsEvents.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.ApplicationName))
            events = events.Where(x => x.ApplicationName == filter.ApplicationName);

        if (!string.IsNullOrWhiteSpace(eventName))
            events = events.Where(x => x.EventName == eventName);

        if (filter.FromUtc.HasValue)
            events = events.Where(x => x.TimestampUtc >= filter.FromUtc.Value);

        if (filter.ToUtc.HasValue)
            events = events.Where(x => x.TimestampUtc <= filter.ToUtc.Value);

        var points = await events
            .GroupBy(x => x.TimestampUtc.Date)
            .Select(g => new TimeSeriesPointDto(
                g.Key,
                g.LongCount(),
                g.Where(e => e.UserId != null).Select(e => e.UserId).Distinct().LongCount(),
                g.Where(e => e.SessionId != null).Select(e => e.SessionId).Distinct().LongCount(),
                g.Sum(e => e.NumericValue ?? 0m)))
            .OrderBy(p => p.DateUtc)
            .ToListAsync(cancellationToken);

        return points;
    }

    public IReadOnlyList<TableSchemaMetadataDto> GetSchemaMetadata()
    {
        var result = new List<TableSchemaMetadataDto>();

        foreach (var entityType in _db.Model.GetEntityTypes())
        {
            var tableName = entityType.GetTableName();
            if (string.IsNullOrEmpty(tableName))
                continue;

            var schemaName = entityType.GetSchema() ?? "dbo";
            var storeObject = StoreObjectIdentifier.Table(tableName, schemaName);

            var columns = entityType.GetProperties()
                .Select(p => new ColumnMetadataDto(
                    PropertyName: p.Name,
                    ColumnName: p.GetColumnName(storeObject) ?? p.Name,
                    StoreType: p.GetColumnType(storeObject),
                    IsNullable: p.IsNullable,
                    MaxLength: p.GetMaxLength(),
                    IsPrimaryKey: p.IsPrimaryKey()))
                .ToList();

            result.Add(new TableSchemaMetadataDto(schemaName, tableName, columns));
        }

        return result;
    }
}
