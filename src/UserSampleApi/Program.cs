using CentralAnalytics.SDK.Extensions;
using UserSampleApi.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddCentralAnalyticsLogging(opt =>
{
    opt.ConnectionString = builder.Configuration.GetConnectionString("AnalyticsDb")
        ?? "Server=(localdb)\\MSSQLLocalDB;Database=CentralAnalyticsTestDb;Trusted_Connection=True;TrustServerCertificate=True;";
    opt.ApplicationName = "UserSampleApi";
    opt.Environment = builder.Environment.EnvironmentName;
    opt.SchemaName = "analytics";
    opt.EnableAutoMigrations = true;
    opt.CaptureILogger = true;
    opt.CaptureHttpRequests = true;
});

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseCentralAnalyticsTracking();

// Read-only analytics & logging endpoints (/analytics/logs, /audits, /events, /rollups, /summary, /timeseries, /schema)
app.MapCentralAnalyticsEndpoints("/analytics");

app.MapControllers();
app.Run();
