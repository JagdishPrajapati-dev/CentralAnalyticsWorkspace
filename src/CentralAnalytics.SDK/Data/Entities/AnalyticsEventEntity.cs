namespace CentralAnalytics.SDK.Data.Entities;

public sealed class AnalyticsEventEntity
{
    public Guid Id { get; set; }
    public string ApplicationName { get; set; } = string.Empty;
    public string Environment { get; set; } = string.Empty;
    public string EventName { get; set; } = string.Empty;
    public string Category { get; set; } = "General";
    public string? EntityType { get; set; }
    public string? EntityId { get; set; }
    public string? Path { get; set; }
    public string? HttpMethod { get; set; }
    public int? StatusCode { get; set; }
    public double? DurationMs { get; set; }
    public string? Referrer { get; set; }
    public string? UserId { get; set; }
    public string? SessionId { get; set; }
    public string? CorrelationId { get; set; }
    public decimal? NumericValue { get; set; }
    public string? Currency { get; set; }
    public string? PropertiesJson { get; set; }
    public DateTime TimestampUtc { get; set; }
}
