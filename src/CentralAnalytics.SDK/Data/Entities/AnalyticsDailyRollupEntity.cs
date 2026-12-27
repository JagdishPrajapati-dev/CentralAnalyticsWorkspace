namespace CentralAnalytics.SDK.Data.Entities;

public sealed class AnalyticsDailyRollupEntity
{
    public Guid Id { get; set; }
    public string ApplicationName { get; set; } = string.Empty;
    public DateTime DateUtc { get; set; }
    public string EventName { get; set; } = string.Empty;
    public string Category { get; set; } = "General";
    public long EventCount { get; set; }
    public long UniqueUsers { get; set; }
    public long UniqueSessions { get; set; }
    public decimal TotalNumericValue { get; set; }
    public double AvgDurationMs { get; set; }
    public DateTime LastUpdatedUtc { get; set; }
}
