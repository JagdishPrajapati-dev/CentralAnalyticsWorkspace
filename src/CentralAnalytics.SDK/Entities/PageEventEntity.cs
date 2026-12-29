namespace CentralAnalytics.SDK.Entities;

public sealed class PageEventEntity
{
    public long Id { get; set; }
    public string ApplicationName { get; set; } = string.Empty;
    public string EventType { get; set; } = "PageView";
    public string ContentType { get; set; } = "Page";
    public string? ContentId { get; set; }
    public string Path { get; set; } = string.Empty;
    public string? SessionId { get; set; }
    public string? ActorId { get; set; }
    public string? Referrer { get; set; }
    public int? DurationMs { get; set; }
    public string? MetadataJson { get; set; }
    public string? CorrelationId { get; set; }
    public DateTimeOffset TimestampUtc { get; set; }
}
