using CentralAnalytics.SDK.Abstractions;
using CentralAnalytics.SDK.Data;
using CentralAnalytics.SDK.Data.Entities;
using CentralAnalytics.SDK.Entities;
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

        if (filter.FromDate.HasValue)
            query = query.Where(x => x.TimestampUtc >= filter.FromDate.Value);

        if (filter.ToDate.HasValue)
            query = query.Where(x => x.TimestampUtc <= filter.ToDate.Value);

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

        if (filter.FromDate.HasValue)
            query = query.Where(x => x.TimestampUtc >= filter.FromDate.Value);

        if (filter.ToDate.HasValue)
            query = query.Where(x => x.TimestampUtc <= filter.ToDate.Value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.TimestampUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<CrudAuditLogEntity>(items, total, page, pageSize);
    }

    public async Task<PagedResult<PageEventEntity>> GetPageEventsAsync(
        PageEventQueryFilter filter,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 200);

        var query = _db.PageEvents.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.ApplicationName))
            query = query.Where(x => x.ApplicationName == filter.ApplicationName);

        if (!string.IsNullOrWhiteSpace(filter.EventType))
            query = query.Where(x => x.EventType == filter.EventType);

        if (!string.IsNullOrWhiteSpace(filter.ContentType))
            query = query.Where(x => x.ContentType == filter.ContentType);

        if (!string.IsNullOrWhiteSpace(filter.ContentId))
            query = query.Where(x => x.ContentId == filter.ContentId);

        if (!string.IsNullOrWhiteSpace(filter.ActorId))
            query = query.Where(x => x.ActorId == filter.ActorId);

        if (!string.IsNullOrWhiteSpace(filter.SessionId))
            query = query.Where(x => x.SessionId == filter.SessionId);

        if (!string.IsNullOrWhiteSpace(filter.CorrelationId))
            query = query.Where(x => x.CorrelationId == filter.CorrelationId);

        if (filter.FromDate.HasValue)
            query = query.Where(x => x.TimestampUtc >= filter.FromDate.Value);

        if (filter.ToDate.HasValue)
            query = query.Where(x => x.TimestampUtc <= filter.ToDate.Value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.TimestampUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PageEventEntity>(items, total, page, pageSize);
    }

    public async Task<ContentInsightsDto> GetContentInsightsAsync(
        string contentType,
        string contentId,
        string? applicationName = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.PageEvents.AsNoTracking()
            .Where(x => x.ContentType == contentType && x.ContentId == contentId);

        if (!string.IsNullOrWhiteSpace(applicationName))
            query = query.Where(x => x.ApplicationName == applicationName);

        var rows = await query
            .GroupBy(x => x.EventType)
            .Select(g => new { EventType = g.Key, Count = g.LongCount() })
            .ToListAsync(cancellationToken);

        var reach = await query
            .Where(x => x.ActorId != null || x.SessionId != null)
            .Select(x => x.ActorId ?? x.SessionId)
            .Distinct()
            .LongCountAsync(cancellationToken);

        var avgDuration = await query
            .Where(x => x.DurationMs != null)
            .Select(x => (double?)x.DurationMs)
            .AverageAsync(cancellationToken) ?? 0d;

        var breakdown = rows.ToDictionary(r => r.EventType, r => r.Count, StringComparer.OrdinalIgnoreCase);

        long CountOf(params string[] names) =>
            names.Sum(n => breakdown.TryGetValue(n, out var c) ? c : 0L);

        var views = CountOf("PageView", "page_view", "View", "view", "Impression", "impression");
        var likes = CountOf("Like", "like", "Liked", "liked");
        var comments = CountOf("Comment", "comment", "Commented", "commented");
        var shares = CountOf("Share", "share", "Shared", "shared");
        var saves = CountOf("Save", "save", "Saved", "saved", "Bookmark", "bookmark");
        var totalEngagement = likes + comments + shares + saves;
        var denominator = reach > 0 ? reach : views;
        var engagementRate = denominator > 0 ? Math.Round((double)totalEngagement / denominator * 100d, 2) : 0d;

        return new ContentInsightsDto(
            ContentType: contentType,
            ContentId: contentId,
            Views: views,
            Reach: reach,
            Likes: likes,
            Comments: comments,
            Shares: shares,
            Saves: saves,
            TotalEngagement: totalEngagement,
            EngagementRatePercent: engagementRate,
            AverageDurationMs: Math.Round(avgDuration, 2),
            EventBreakdown: breakdown);
    }

    public async Task<GrowthInsightsDto> GetGrowthInsightsAsync(
        string? eventType = null,
        string? contentType = null,
        string? applicationName = null,
        int days = 7,
        CancellationToken cancellationToken = default)
    {
        var periodDays = Math.Clamp(days, 1, 365);
        var currentTo = DateTimeOffset.UtcNow;
        var currentFrom = currentTo.AddDays(-periodDays);
        var previousFrom = currentFrom.AddDays(-periodDays);

        var baseQuery = _db.PageEvents.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(applicationName))
            baseQuery = baseQuery.Where(x => x.ApplicationName == applicationName);

        if (!string.IsNullOrWhiteSpace(eventType))
            baseQuery = baseQuery.Where(x => x.EventType == eventType);

        if (!string.IsNullOrWhiteSpace(contentType))
            baseQuery = baseQuery.Where(x => x.ContentType == contentType);

        var currentQuery = baseQuery.Where(x => x.TimestampUtc >= currentFrom && x.TimestampUtc <= currentTo);
        var previousQuery = baseQuery.Where(x => x.TimestampUtc >= previousFrom && x.TimestampUtc < currentFrom);

        var currentCount = await currentQuery.LongCountAsync(cancellationToken);
        var previousCount = await previousQuery.LongCountAsync(cancellationToken);

        var currentReach = await currentQuery
            .Where(x => x.ActorId != null || x.SessionId != null)
            .Select(x => x.ActorId ?? x.SessionId)
            .Distinct()
            .LongCountAsync(cancellationToken);

        var previousReach = await previousQuery
            .Where(x => x.ActorId != null || x.SessionId != null)
            .Select(x => x.ActorId ?? x.SessionId)
            .Distinct()
            .LongCountAsync(cancellationToken);

        return new GrowthInsightsDto(
            EventType: eventType,
            ContentType: contentType,
            PeriodDays: periodDays,
            CurrentCount: currentCount,
            PreviousCount: previousCount,
            GrowthDelta: currentCount - previousCount,
            GrowthPercent: CalcGrowthPercent(currentCount, previousCount),
            CurrentReach: currentReach,
            PreviousReach: previousReach,
            ReachGrowthPercent: CalcGrowthPercent(currentReach, previousReach));
    }

    public async Task<IReadOnlyList<TopContentDto>> GetTopContentAsync(
        string? contentType = null,
        string? applicationName = null,
        int days = 30,
        int topCount = 10,
        CancellationToken cancellationToken = default)
    {
        var periodDays = Math.Clamp(days, 1, 365);
        var limit = Math.Clamp(topCount, 1, 100);
        var since = DateTimeOffset.UtcNow.AddDays(-periodDays);

        var query = _db.PageEvents.AsNoTracking()
            .Where(x => x.TimestampUtc >= since && x.ContentId != null);

        if (!string.IsNullOrWhiteSpace(applicationName))
            query = query.Where(x => x.ApplicationName == applicationName);

        if (!string.IsNullOrWhiteSpace(contentType))
            query = query.Where(x => x.ContentType == contentType);

        var raw = await query
            .Select(x => new
            {
                x.ContentType,
                ContentId = x.ContentId!,
                x.EventType,
                Viewer = x.ActorId ?? x.SessionId
            })
            .ToListAsync(cancellationToken);

        var viewEvents = new HashSet<string>(["PageView", "page_view", "View", "view", "Impression", "impression"], StringComparer.OrdinalIgnoreCase);
        var engagementEvents = new HashSet<string>(["Like", "like", "Liked", "liked", "Comment", "comment", "Commented", "commented", "Share", "share", "Shared", "shared", "Save", "save", "Saved", "saved", "Bookmark", "bookmark"], StringComparer.OrdinalIgnoreCase);

        return raw
            .GroupBy(x => (x.ContentType, x.ContentId))
            .Select(g =>
            {
                var views = g.LongCount(x => viewEvents.Contains(x.EventType));
                var reach = g.Where(x => x.Viewer != null).Select(x => x.Viewer!).Distinct().LongCount();
                var engagement = g.LongCount(x => engagementEvents.Contains(x.EventType));
                var denominator = reach > 0 ? reach : views;
                var rate = denominator > 0 ? Math.Round((double)engagement / denominator * 100d, 2) : 0d;

                return new TopContentDto(
                    ContentType: g.Key.ContentType,
                    ContentId: g.Key.ContentId,
                    Views: views,
                    Reach: reach,
                    TotalEngagement: engagement,
                    EngagementRatePercent: rate);
            })
            .OrderByDescending(x => x.TotalEngagement)
            .ThenByDescending(x => x.Views)
            .Take(limit)
            .ToList();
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

    private static double CalcGrowthPercent(double current, double previous)
    {
        if (previous <= 0)
            return current > 0 ? 100d : 0d;

        return Math.Round((current - previous) / previous * 100d, 2);
    }
}
