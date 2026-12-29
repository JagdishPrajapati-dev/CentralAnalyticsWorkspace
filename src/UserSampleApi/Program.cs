using CentralAnalytics.SDK.Extensions;
using Microsoft.EntityFrameworkCore;
using UserSampleApi.Data;
using UserSampleApi.Middleware;
using UserSampleApi.Services;

var builder = WebApplication.CreateBuilder(args);

var analyticsLogsConnectionString =
    builder.Configuration.GetConnectionString("AnalyticsLogsDb")
    ?? builder.Configuration.GetConnectionString("AnalyticsDb")
    ?? throw new InvalidOperationException(
        "Missing ConnectionStrings:AnalyticsLogsDb or AnalyticsDb.");

var applicationConnectionString =
    builder.Configuration.GetConnectionString("AnalyticsDb")
    ?? throw new InvalidOperationException(
        "Missing ConnectionStrings:AnalyticsDb.");

builder.Services.AddCentralAnalyticsLogging(opt =>
{
    opt.ConnectionString = analyticsLogsConnectionString;
    opt.ApplicationName = "UserSampleApi";
    opt.Environment = builder.Environment.EnvironmentName;
    opt.SchemaName = "analytics";
    opt.EnableAutoMigrations = true;
    opt.CaptureILogger = true;
    opt.CaptureHttpRequests = true;
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(applicationConnectionString));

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
app.UseCentralAnalyticsTracking();

// Read-only endpoints: /analytics/logs, /audits, /events, /rollups, /summary, /timeseries, /schema
app.MapCentralAnalyticsEndpoints("/analytics");

app.MapControllers();

app.Run();
