using CentralAnalytics.SDK.Data.Entities;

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

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize);

public interface IAnalyticsQueryService
{
    Task<PagedResult<OperationLogEntity>> GetOperationLogsAsync(
        LogQueryFilter filter,
        CancellationToken cancellationToken = default);

    Task<PagedResult<CrudAuditLogEntity>> GetCrudAuditLogsAsync(
        CrudAuditQueryFilter filter,
        CancellationToken cancellationToken = default);
}