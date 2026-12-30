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
    public bool AutoTrackRequests { get; set; } = true;
    public bool AutoMapEndpoints { get; set; } = true;
    public string EndpointsRoutePrefix { get; set; } = "/analytics";

    public bool EnableCrudAuditing { get; set; } = true;

    public string[] ExcludedAuditProperties { get; set; } =
    [
        "Password",
    "PasswordHash",
    "Token",
    "AccessToken",
    "RefreshToken",
    "Secret",
    "ApiKey"
    ];
}
