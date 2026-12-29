using CentralAnalytics.SDK.Data.Entities;

namespace CentralAnalytics.SDK.Abstractions;

public sealed record LogQueryFilter(
    string? ApplicationName = null,
    string? Level = null,
    string? CorrelationId = null,
    string? Search = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    int Page = 1,
    int PageSize = 50);

public sealed record CrudAuditQueryFilter(
    string? ApplicationName = null,
    string? EntityName = null,
    string? Operation = null,
    string? RecordId = null,
    string? ActorId = null,
    string? CorrelationId = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    int Page = 1,
    int PageSize = 50);

public sealed record AnalyticsEventQueryFilter(
    string? ApplicationName = null,
    string? EventName = null,
    string? Category = null,
    string? EntityType = null,
    string? EntityId = null,
    string? UserId = null,
    string? SessionId = null,
    string? CorrelationId = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    int Page = 1,
    int PageSize = 50);

public sealed record RollupQueryFilter(
    string? ApplicationName = null,
    string? EventName = null,
    string? Category = null,
    DateTime? FromDateUtc = null,
    DateTime? ToDateUtc = null,
    int Page = 1,
    int PageSize = 100);

public sealed record SummaryQueryFilter(
    string? ApplicationName = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    int TopCount = 10);

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record TopItemMetric(
    string Key,
    long Count,
    decimal TotalValue);

public sealed record DashboardSummaryDto(
    long TotalLogs,
    long TotalErrorLogs,
    long TotalCrudAudits,
    long TotalEvents,
    long UniqueUsers,
    long UniqueSessions,
    decimal TotalNumericValue,
    double AverageDurationMs,
    IReadOnlyList<TopItemMetric> TopEvents,
    IReadOnlyList<TopItemMetric> TopPaths);

public sealed record TimeSeriesPointDto(
    DateTime DateUtc,
    long EventCount,
    long UniqueUsers,
    long UniqueSessions,
    decimal TotalNumericValue);

public sealed record ColumnMetadataDto(
    string PropertyName,
    string ColumnName,
    string StoreType,
    bool IsNullable,
    int? MaxLength,
    bool IsPrimaryKey);

public sealed record TableSchemaMetadataDto(
    string SchemaName,
    string TableName,
    IReadOnlyList<ColumnMetadataDto> Columns);

public sealed record GrowthComparisonDto(
    string? EventName,
    int PeriodDays,
    DateTime CurrentFromUtc,
    DateTime CurrentToUtc,
    long CurrentCount,
    long PreviousCount,
    long GrowthDelta,
    double GrowthPercent,
    long CurrentReach,
    long PreviousReach,
    double ReachGrowthPercent,
    decimal CurrentValue,
    decimal PreviousValue,
    double ValueGrowthPercent);

public sealed record EntityInsightsDto(
    string EntityType,
    string EntityId,
    long Views,
    long Reach,
    long Likes,
    long Comments,
    long Shares,
    long Saves,
    long TotalEngagement,
    double EngagementRatePercent,
    decimal TotalValue,
    IReadOnlyDictionary<string, long> EventBreakdown);

public sealed record TopContentItemDto(
    string EntityType,
    string EntityId,
    long Views,
    long Reach,
    long TotalEngagement,
    double EngagementRatePercent,
    decimal TotalValue);

public sealed record ActivityBucketDto(
    string Label,
    long EventCount,
    long UniqueUsers);

public sealed record AudienceActivityDto(
    int PeriodDays,
    IReadOnlyList<ActivityBucketDto> ByHourUtc,
    IReadOnlyList<ActivityBucketDto> ByDayOfWeek);

public interface IAnalyticsQueryService
{
    Task<PagedResult<OperationLogEntity>> GetOperationLogsAsync(
        LogQueryFilter filter,
        CancellationToken cancellationToken = default);

    Task<PagedResult<CrudAuditLogEntity>> GetCrudAuditLogsAsync(
        CrudAuditQueryFilter filter,
        CancellationToken cancellationToken = default);

    Task<PagedResult<AnalyticsEventEntity>> GetAnalyticsEventsAsync(
        AnalyticsEventQueryFilter filter,
        CancellationToken cancellationToken = default);

    Task<PagedResult<AnalyticsDailyRollupEntity>> GetDailyRollupsAsync(
        RollupQueryFilter filter,
        CancellationToken cancellationToken = default);

    Task<DashboardSummaryDto> GetDashboardSummaryAsync(
        SummaryQueryFilter filter,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TimeSeriesPointDto>> GetTimeSeriesAsync(
        SummaryQueryFilter filter,
        string? eventName = null,
        CancellationToken cancellationToken = default);

    Task<GrowthComparisonDto> GetGrowthInsightsAsync(
        string? applicationName = null,
        string? eventName = null,
        int days = 7,
        CancellationToken cancellationToken = default);

    Task<EntityInsightsDto> GetEntityInsightsAsync(
        string entityType,
        string entityId,
        string? applicationName = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TopContentItemDto>> GetTopContentInsightsAsync(
        string? entityType = null,
        string? applicationName = null,
        int days = 30,
        int topCount = 10,
        CancellationToken cancellationToken = default);

    Task<AudienceActivityDto> GetAudienceActivityAsync(
        string? applicationName = null,
        int days = 30,
        CancellationToken cancellationToken = default);

    IReadOnlyList<TableSchemaMetadataDto> GetSchemaMetadata();
}
