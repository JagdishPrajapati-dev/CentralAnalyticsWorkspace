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

app.MapControllers();

app.Run();