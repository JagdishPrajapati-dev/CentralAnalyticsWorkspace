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

public sealed record AnalyticsEventEntry(
    string EventName,
    string Category = "General",
    string? EntityType = null,
    string? EntityId = null,
    string? Path = null,
    string? HttpMethod = null,
    int? StatusCode = null,
    double? DurationMs = null,
    string? Referrer = null,
    string? UserId = null,
    string? SessionId = null,
    string? CorrelationId = null,
    decimal? NumericValue = null,
    string? Currency = null,
    string? PropertiesJson = null);

public interface IAppLogService
{
    bool Log(string level, string category, string message, object? metadata = null, string? correlationId = null, string? userId = null);
    bool LogError(string category, Exception exception, string? message = null, object? metadata = null, string? correlationId = null, string? userId = null);
    bool LogCrud(string entityName, CrudOperation operation, string? recordId, string? actorId = null, object? changes = null, string? correlationId = null);

    bool TrackEvent(
        string eventName,
        string category = "General",
        string? entityType = null,
        string? entityId = null,
        string? path = null,
        string? httpMethod = null,
        int? statusCode = null,
        double? durationMs = null,
        string? referrer = null,
        string? userId = null,
        string? sessionId = null,
        string? correlationId = null,
        decimal? numericValue = null,
        string? currency = null,
        object? properties = null);

    bool TrackPageView(
        string path,
        string? entityType = null,
        string? entityId = null,
        string? referrer = null,
        string? userId = null,
        string? sessionId = null,
        string? correlationId = null,
        double? durationMs = null,
        object? properties = null);
}
