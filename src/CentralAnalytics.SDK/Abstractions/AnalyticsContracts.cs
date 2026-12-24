namespace CentralAnalytics.SDK.Abstractions;

public enum CrudOperation
{
    Create,
    Read,
    Update,
    Delete
}

public sealed record LogEntry(
    string Level,
    string Category,
    string Message,
    string Source = "Manual",
    string? Exception = null,
    string? CorrelationId = null,
    string? RequestPath = null,
    int? StatusCode = null,
    string? UserId = null,
    string? MetadataJson = null);

public sealed record CrudAuditEntry(
    string EntityName,
    CrudOperation Operation,
    string? RecordId,
    string? ActorId = null,
    string? CorrelationId = null,
    string? ChangesJson = null);

public interface IAppLogService
{
    bool Log(string level, string category, string message, object? metadata = null, string? correlationId = null, string? userId = null);
    bool LogError(string category, Exception exception, string? message = null, object? metadata = null, string? correlationId = null, string? userId = null);
    bool LogCrud(string entityName, CrudOperation operation, string? recordId, string? actorId = null, object? changes = null, string? correlationId = null);
}