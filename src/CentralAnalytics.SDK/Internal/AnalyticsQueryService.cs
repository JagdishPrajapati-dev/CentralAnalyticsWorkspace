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

    public async Task<GrowthComparisonDto> GetGrowthInsightsAsync(
        string? applicationName = null,
        string? eventName = null,
        int days = 7,
        CancellationToken cancellationToken = default)
    {
        var periodDays = Math.Clamp(days, 1, 365);
        var currentTo = DateTime.UtcNow;
        var currentFrom = currentTo.AddDays(-periodDays);
        var previousFrom = currentFrom.AddDays(-periodDays);

        var baseQuery = _db.AnalyticsEvents.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(applicationName))
            baseQuery = baseQuery.Where(x => x.ApplicationName == applicationName);

        if (!string.IsNullOrWhiteSpace(eventName))
            baseQuery = baseQuery.Where(x => x.EventName == eventName);

        var currentQuery = baseQuery.Where(x => x.TimestampUtc >= currentFrom && x.TimestampUtc <= currentTo);
        var previousQuery = baseQuery.Where(x => x.TimestampUtc >= previousFrom && x.TimestampUtc < currentFrom);

        var currentCount = await currentQuery.LongCountAsync(cancellationToken);
        var previousCount = await previousQuery.LongCountAsync(cancellationToken);

        var currentReach = await currentQuery
            .Where(x => x.UserId != null || x.SessionId != null)
            .Select(x => x.UserId ?? x.SessionId)
            .Distinct()
            .LongCountAsync(cancellationToken);

        var previousReach = await previousQuery
            .Where(x => x.UserId != null || x.SessionId != null)
            .Select(x => x.UserId ?? x.SessionId)
            .Distinct()
            .LongCountAsync(cancellationToken);

        var currentValue = await currentQuery.SumAsync(x => x.NumericValue ?? 0m, cancellationToken);
        var previousValue = await previousQuery.SumAsync(x => x.NumericValue ?? 0m, cancellationToken);

        return new GrowthComparisonDto(
            EventName: eventName,
            PeriodDays: periodDays,
            CurrentFromUtc: currentFrom,
            CurrentToUtc: currentTo,
            CurrentCount: currentCount,
            PreviousCount: previousCount,
            GrowthDelta: currentCount - previousCount,
            GrowthPercent: CalcGrowthPercent(currentCount, previousCount),
            CurrentReach: currentReach,
            PreviousReach: previousReach,
            ReachGrowthPercent: CalcGrowthPercent(currentReach, previousReach),
            CurrentValue: currentValue,
            PreviousValue: previousValue,
            ValueGrowthPercent: CalcGrowthPercent((double)currentValue, (double)previousValue));
    }

    public async Task<EntityInsightsDto> GetEntityInsightsAsync(
        string entityType,
        string entityId,
        string? applicationName = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.AnalyticsEvents.AsNoTracking()
            .Where(x => x.EntityType == entityType && x.EntityId == entityId);

        if (!string.IsNullOrWhiteSpace(applicationName))
            query = query.Where(x => x.ApplicationName == applicationName);

        var rows = await query
            .GroupBy(x => x.EventName)
            .Select(g => new
            {
                EventName = g.Key,
                Count = g.LongCount(),
                Value = g.Sum(x => x.NumericValue ?? 0m)
            })
            .ToListAsync(cancellationToken);

        var reach = await query
            .Where(x => x.UserId != null || x.SessionId != null)
            .Select(x => x.UserId ?? x.SessionId)
            .Distinct()
            .LongCountAsync(cancellationToken);

        var breakdown = rows.ToDictionary(r => r.EventName, r => r.Count, StringComparer.OrdinalIgnoreCase);

        long CountOf(params string[] names) =>
            names.Sum(n => breakdown.TryGetValue(n, out var c) ? c : 0L);

        var views = CountOf("page_view", "view", "impression");
        var likes = CountOf("like", "liked");
        var comments = CountOf("comment", "commented");
        var shares = CountOf("share", "shared");
        var saves = CountOf("save", "saved", "bookmark");
        var totalEngagement = likes + comments + shares + saves;
        var denominator = reach > 0 ? reach : views;
        var engagementRate = denominator > 0 ? Math.Round((double)totalEngagement / denominator * 100d, 2) : 0d;
        var totalValue = rows.Sum(r => r.Value);

        return new EntityInsightsDto(
            EntityType: entityType,
            EntityId: entityId,
            Views: views,
            Reach: reach,
            Likes: likes,
            Comments: comments,
            Shares: shares,
            Saves: saves,
            TotalEngagement: totalEngagement,
            EngagementRatePercent: engagementRate,
            TotalValue: totalValue,
            EventBreakdown: breakdown);
    }

    public async Task<IReadOnlyList<TopContentItemDto>> GetTopContentInsightsAsync(
        string? entityType = null,
        string? applicationName = null,
        int days = 30,
        int topCount = 10,
        CancellationToken cancellationToken = default)
    {
        var periodDays = Math.Clamp(days, 1, 365);
        var limit = Math.Clamp(topCount, 1, 100);
        var since = DateTime.UtcNow.AddDays(-periodDays);

        var query = _db.AnalyticsEvents.AsNoTracking()
            .Where(x => x.TimestampUtc >= since && x.EntityType != null && x.EntityId != null);

        if (!string.IsNullOrWhiteSpace(applicationName))
            query = query.Where(x => x.ApplicationName == applicationName);

        if (!string.IsNullOrWhiteSpace(entityType))
            query = query.Where(x => x.EntityType == entityType);

        var raw = await query
            .Select(x => new
            {
                EntityType = x.EntityType!,
                EntityId = x.EntityId!,
                x.EventName,
                Viewer = x.UserId ?? x.SessionId,
                Value = x.NumericValue ?? 0m
            })
            .ToListAsync(cancellationToken);

        var viewEvents = new HashSet<string>(["page_view", "view", "impression"], StringComparer.OrdinalIgnoreCase);
        var engagementEvents = new HashSet<string>(["like", "liked", "comment", "commented", "share", "shared", "save", "saved", "bookmark"], StringComparer.OrdinalIgnoreCase);

        return raw
            .GroupBy(x => (x.EntityType, x.EntityId))
            .Select(g =>
            {
                var views = g.LongCount(x => viewEvents.Contains(x.EventName));
                var reach = g.Where(x => x.Viewer != null).Select(x => x.Viewer!).Distinct().LongCount();
                var engagement = g.LongCount(x => engagementEvents.Contains(x.EventName));
                var denominator = reach > 0 ? reach : views;
                var rate = denominator > 0 ? Math.Round((double)engagement / denominator * 100d, 2) : 0d;

                return new TopContentItemDto(
                    EntityType: g.Key.EntityType,
                    EntityId: g.Key.EntityId,
                    Views: views,
                    Reach: reach,
                    TotalEngagement: engagement,
                    EngagementRatePercent: rate,
                    TotalValue: g.Sum(x => x.Value));
            })
            .OrderByDescending(x => x.TotalEngagement)
            .ThenByDescending(x => x.Views)
            .Take(limit)
            .ToList();
    }

    public async Task<AudienceActivityDto> GetAudienceActivityAsync(
        string? applicationName = null,
        int days = 30,
        CancellationToken cancellationToken = default)
    {
        var periodDays = Math.Clamp(days, 1, 365);
        var since = DateTime.UtcNow.AddDays(-periodDays);

        var query = _db.AnalyticsEvents.AsNoTracking()
            .Where(x => x.TimestampUtc >= since);

        if (!string.IsNullOrWhiteSpace(applicationName))
            query = query.Where(x => x.ApplicationName == applicationName);

        var raw = await query
            .Select(x => new
            {
                x.TimestampUtc,
                Viewer = x.UserId ?? x.SessionId
            })
            .ToListAsync(cancellationToken);

        var byHour = Enumerable.Range(0, 24)
            .Select(hour =>
            {
                var slice = raw.Where(x => x.TimestampUtc.Hour == hour).ToList();
                var unique = slice.Where(x => x.Viewer != null).Select(x => x.Viewer!).Distinct().LongCount();
                return new ActivityBucketDto($"{hour:D2}:00", slice.Count, unique);
            })
            .ToList();

        var byDay = Enum.GetValues<DayOfWeek>()
            .Select(dow =>
            {
                var slice = raw.Where(x => x.TimestampUtc.DayOfWeek == dow).ToList();
                var unique = slice.Where(x => x.Viewer != null).Select(x => x.Viewer!).Distinct().LongCount();
                return new ActivityBucketDto(dow.ToString(), slice.Count, unique);
            })
            .ToList();

        return new AudienceActivityDto(periodDays, byHour, byDay);
    }

    private static double CalcGrowthPercent(double current, double previous)
    {
        if (previous <= 0)
            return current > 0 ? 100d : 0d;

        return Math.Round((current - previous) / previous * 100d, 2);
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
