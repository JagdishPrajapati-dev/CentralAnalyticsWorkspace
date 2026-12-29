namespace CentralAnalytics.SDK.Configuration;

public class CentralAnalyticsOptions
{
    public string ConnectionString { get; set; } = string.Empty;
    public string ApplicationName { get; set; } = "SampleApi";
    public string Environment { get; set; } = "Development";
    public string SchemaName { get; set; } = "analytics";
    public int ChannelCapacity { get; set; } = 10_000;
    public int BatchSize { get; set; } = 100;
    public int FlushIntervalSeconds { get; set; } = 2;
    public int MaxTextLength { get; set; } = 8_000;
    public bool EnableAutoMigrations { get; set; } = false;
    public bool CaptureILogger { get; set; } = true;
    public bool CaptureHttpRequests { get; set; } = true;
    public int RollupIntervalMinutes { get; set; } = 5;
    public int LogRetentionDays { get; set; } = 30;
    public int EventRetentionDays { get; set; } = 90;
    public int RetentionCheckIntervalHours { get; set; } = 6;
    public string[] ExcludedRequestPaths { get; set; } = ["/analytics", "/health", "/favicon.ico", "/swagger", "/openapi"];
}
