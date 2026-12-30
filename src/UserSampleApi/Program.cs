using CentralAnalytics.SDK.Abstractions;
using CentralAnalytics.SDK.Extensions;
using Microsoft.EntityFrameworkCore;
using UserSampleApi.Data;
using UserSampleApi.Middleware;
using UserSampleApi.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString =
    builder.Configuration.GetConnectionString("AnalyticsDb")
    ?? throw new InvalidOperationException(
        "Missing ConnectionStrings:AnalyticsDb.");

builder.Services.AddCentralAnalyticsLogging(opt =>
{
    opt.ConnectionString = connectionString;
    opt.ApplicationName = "UserSampleApi";
    opt.Environment = builder.Environment.EnvironmentName;
    opt.SchemaName = "analytics";
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddScoped<IUserService, UserService>();

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<CorrelationIdMiddleware>();

app.MapGet("/analytics/logs", async (
    [AsParameters] LogQueryFilter filter,
    IAnalyticsQueryService queryService,
    CancellationToken ct) =>
    Results.Ok(await queryService.GetOperationLogsAsync(filter, ct)));

app.MapGet("/analytics/audits", async (
    [AsParameters] CrudAuditQueryFilter filter,
    IAnalyticsQueryService queryService,
    CancellationToken ct) =>
    Results.Ok(await queryService.GetCrudAuditLogsAsync(filter, ct)));

app.MapGet("/analytics/page-events", async (
    [AsParameters] PageEventQueryFilter filter,
    IAnalyticsQueryService queryService,
    CancellationToken ct) =>
    Results.Ok(await queryService.GetPageEventsAsync(filter, ct)));

app.MapGet("/analytics/insights/content", async (
    string contentType,
    string contentId,
    string? applicationName,
    IAnalyticsQueryService queryService,
    CancellationToken ct) =>
    Results.Ok(await queryService.GetContentInsightsAsync(contentType, contentId, applicationName, ct)));

app.MapGet("/analytics/insights/growth", async (
    string? eventType,
    string? contentType,
    string? applicationName,
    int? days,
    IAnalyticsQueryService queryService,
    CancellationToken ct) =>
    Results.Ok(await queryService.GetGrowthInsightsAsync(
        eventType,
        contentType,
        applicationName,
        days is null or <= 0 ? 7 : days.Value,
        ct)));

app.MapGet("/analytics/insights/top-content", async (
    string? contentType,
    string? applicationName,
    int? days,
    int? topCount,
    IAnalyticsQueryService queryService,
    CancellationToken ct) =>
    Results.Ok(await queryService.GetTopContentAsync(
        contentType,
        applicationName,
        days is null or <= 0 ? 30 : days.Value,
        topCount is null or <= 0 ? 10 : topCount.Value,
        ct)));

app.MapGet("/analytics/schema", (IAnalyticsQueryService queryService) =>
    Results.Ok(queryService.GetSchemaMetadata()));

app.MapControllers();

app.Run();