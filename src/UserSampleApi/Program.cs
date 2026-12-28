using CentralAnalytics.SDK.Abstractions;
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
});

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();

app.MapGet("/analytics/logs", async(
    [AsParameters] LogQueryFilter filter,
    IAnalyticsQueryService queryService,
    CancellationToken ct)=> Results.Ok(await queryService.GetOperationLogsAsync(filter,ct)));

app.MapGet("/analytics/audits", async (
    [AsParameters] CrudAuditQueryFilter filter,
    IAnalyticsQueryService queryService,
    CancellationToken ct) => Results.Ok(await queryService.GetCrudAuditLogsAsync(filter, ct)));

app.MapControllers();
app.Run();