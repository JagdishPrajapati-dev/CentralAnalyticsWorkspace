using System.Threading.Channels;

namespace CentralAnalytics.Api.Ingestion;

public sealed record OperationLogIngestDto(
    string ApplicationName,
    string Environment,
    string Level,
    string Category,
    string Message,
    string? Exception,
    string? CorrelationId,
    string? Source,
    string? MetadataJson,
    DateTime? TimestampUtc);

public sealed record BatchOperationLogsRequest(IReadOnlyList<OperationLogIngestDto> Items);

public sealed record CrudAuditIngestDto(
    string ApplicationName,
    string EntityName,
    string Operation,
    string RecordId,
    string? ActorId,
    string? CorrelationId,
    string? ChangesJson,
    DateTime? TimestampUtc);

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed class AnalyticsIngestionQueue
{
    public Channel<OperationLogIngestDto> Logs { get; } = Channel.CreateBounded<OperationLogIngestDto>(
        new BoundedChannelOptions(capacity: 10_000)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });

    public Channel<CrudAuditIngestDto> Audits { get; } = Channel.CreateBounded<CrudAuditIngestDto>(
        new BoundedChannelOptions(capacity: 10_000)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });
}