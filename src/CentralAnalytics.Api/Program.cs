using CentralAnalytics.Api.Ingestion;
using CentralAnalytics.Api.Middleware;
using CentralAnalytics.SDK.Data;
using CentralAnalytics.SDK.Data.Entities;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("AnalyticsDb")
    ?? throw new InvalidOperationException("ConnectionStrings:AnalyticsDb is required.");

builder.Services.AddDbContext<AnalyticsDbContext>(options =>
    options.UseSqlServer(connectionString, sql =>
        sql.MigrationsHistoryTable("__CentralAnalyticsMigrationsHistory", "analytics")));

builder.Services.AddSingleton<AnalyticsIngestionQueue>();
builder.Services.AddHostedService<AnalyticsApiFlusher>();

var app = builder.Build();

// Preserve caller X-Correlation-Id
app.Use(async (context, next) =>
{
    const string header = "X-Correlation-Id";
    var correlationId = context.Request.Headers.TryGetValue(header, out var incoming) &&
                        !string.IsNullOrWhiteSpace(incoming)
        ? incoming.ToString()
        : Guid.NewGuid().ToString("N");

    context.Response.Headers[header] = correlationId;
    await next(context);
});

app.UseMiddleware<ApiKeyMiddleware>();

app.MapGet("/health", () => Results.Ok(new { status = "ok", utc = DateTime.UtcNow }));

// Phase 1 Ingestion: Batch Operation Logs
app.MapPost("/api/v1/analytics/logs/batch", (
    BatchOperationLogsRequest request,
    AnalyticsIngestionQueue queue,
    HttpContext ctx) =>
{
    if (request.Items.Count == 0)
        return Results.BadRequest(new { error = "Items must not be empty." });
    if (request.Items.Count > 500)
        return Results.BadRequest(new { error = "Batch size cannot exceed 500." });

    var headerCorrelation = ctx.Request.Headers["X-Correlation-Id"].FirstOrDefault();
    var accepted = 0;

    foreach (var item in request.Items)
    {
        var normalized = string.IsNullOrWhiteSpace(item.CorrelationId)
            ? item with { CorrelationId = headerCorrelation }
            : item;

        if (queue.Logs.Writer.TryWrite(normalized))
            accepted++;
    }

    return Results.Accepted(value: new { accepted, total = request.Items.Count });
});

// Phase 1 Ingestion: CRUD Audit Log
app.MapPost("/api/v1/analytics/audits", (
    CrudAuditIngestDto request,
    AnalyticsIngestionQueue queue,
    HttpContext ctx) =>
{
    var headerCorrelation = ctx.Request.Headers["X-Correlation-Id"].FirstOrDefault();
    var normalized = string.IsNullOrWhiteSpace(request.CorrelationId)
        ? request with { CorrelationId = headerCorrelation }
        : request;

    var accepted = queue.Audits.Writer.TryWrite(normalized);
    return accepted
        ? Results.Accepted(value: new { accepted = true })
        : Results.StatusCode(StatusCodes.Status429TooManyRequests);
});

// Read-only Query: Operation Logs
app.MapGet("/api/v1/analytics/logs", async (
    AnalyticsDbContext db,
    string? correlationId,
    int page = 1,
    int pageSize = 50,
    CancellationToken ct = default) =>
{
    page = Math.Max(1, page);
    pageSize = Math.Clamp(pageSize, 1, 200);

    var query = db.Set<OperationLogEntity>().AsNoTracking();
    if (!string.IsNullOrWhiteSpace(correlationId))
        query = query.Where(x => x.CorrelationId == correlationId);

    var total = await query.CountAsync(ct);
    var items = await query
        .OrderByDescending(x => x.TimestampUtc)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync(ct);

    return Results.Ok(new PagedResult<OperationLogEntity>(items, total, page, pageSize));
});

// Read-only Query: CRUD Audit Logs
app.MapGet("/api/v1/analytics/audits", async (
    AnalyticsDbContext db,
    string? correlationId,
    int page = 1,
    int pageSize = 50,
    CancellationToken ct = default) =>
{
    page = Math.Max(1, page);
    pageSize = Math.Clamp(pageSize, 1, 200);

    var query = db.Set<CrudAuditLogEntity>().AsNoTracking();
    if (!string.IsNullOrWhiteSpace(correlationId))
        query = query.Where(x => x.CorrelationId == correlationId);

    var total = await query.CountAsync(ct);
    var items = await query
        .OrderByDescending(x => x.TimestampUtc)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync(ct);

    return Results.Ok(new PagedResult<CrudAuditLogEntity>(items, total, page, pageSize));
});

app.Run();