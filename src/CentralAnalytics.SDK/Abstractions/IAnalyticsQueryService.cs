using CentralAnalytics.SDK.Data.Entities;
using CentralAnalytics.SDK.Entities;

namespace CentralAnalytics.SDK.Abstractions;

public sealed record LogQueryFilter(
    string? ApplicationName = null,
    string? Level = null,
    string? CorrelationId = null,
    string? Search = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    int Page = 1,
    int PageSize = 50);

public sealed record CrudAuditQueryFilter(
    string? ApplicationName = null,
    string? EntityName = null,
    string? Operation = null,
    string? RecordId = null,
    string? ActorId = null,
    string? CorrelationId = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    int Page = 1,
    int PageSize = 50);

public sealed record PageEventQueryFilter(
    string? ApplicationName = null,
    string? EventType = null,
    string? ContentType = null,
    string? ContentId = null,
    string? ActorId = null,
    string? SessionId = null,
    string? CorrelationId = null,
    DateTimeOffset? FromDate = null,
    DateTimeOffset? ToDate = null,
    int Page = 1,
    int PageSize = 50);

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record ContentInsightsDto(
    string ContentType,
    string ContentId,
    long Views,
    long Reach,
    long Likes,
    long Comments,
    long Shares,
    long Saves,
    long TotalEngagement,
    double EngagementRatePercent,
    double AverageDurationMs,
    IReadOnlyDictionary<string, long> EventBreakdown);

public sealed record GrowthInsightsDto(
    string? EventType,
    string? ContentType,
    int PeriodDays,
    long CurrentCount,
    long PreviousCount,
    long GrowthDelta,
    double GrowthPercent,
    long CurrentReach,
    long PreviousReach,
    double ReachGrowthPercent);

public sealed record TopContentDto(
    string ContentType,
    string ContentId,
    long Views,
    long Reach,
    long TotalEngagement,
    double EngagementRatePercent);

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

public interface IAnalyticsQueryService
{
    Task<PagedResult<OperationLogEntity>> GetOperationLogsAsync(
        LogQueryFilter filter,
        CancellationToken cancellationToken = default);

    Task<PagedResult<CrudAuditLogEntity>> GetCrudAuditLogsAsync(
        CrudAuditQueryFilter filter,
        CancellationToken cancellationToken = default);

    Task<PagedResult<PageEventEntity>> GetPageEventsAsync(
        PageEventQueryFilter filter,
        CancellationToken cancellationToken = default);

    Task<ContentInsightsDto> GetContentInsightsAsync(
        string contentType,
        string contentId,
        string? applicationName = null,
        CancellationToken cancellationToken = default);

    Task<GrowthInsightsDto> GetGrowthInsightsAsync(
        string? eventType = null,
        string? contentType = null,
        string? applicationName = null,
        int days = 7,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TopContentDto>> GetTopContentAsync(
        string? contentType = null,
        string? applicationName = null,
        int days = 30,
        int topCount = 10,
        CancellationToken cancellationToken = default);

    IReadOnlyList<TableSchemaMetadataDto> GetSchemaMetadata();
}
