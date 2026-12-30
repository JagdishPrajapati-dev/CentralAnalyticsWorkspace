using System.Diagnostics;
using System.Security.Claims;
using CentralAnalytics.SDK.Abstractions;
using CentralAnalytics.SDK.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace CentralAnalytics.SDK.Internal;

/// <summary>
/// Automatically and silently wires CentralAnalytics request tracking and read-only
/// /analytics/* endpoints into the host ASP.NET Core pipeline with zero code required
/// in the host application's Program.cs.
/// </summary>
internal sealed class CentralAnalyticsStartupFilter : IStartupFilter
{
    private readonly CentralAnalyticsOptions _options;

    public CentralAnalyticsStartupFilter(IOptions<CentralAnalyticsOptions> options)
    {
        _options = options.Value;
    }

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        return app =>
        {
            var prefix = string.IsNullOrWhiteSpace(_options.EndpointsRoutePrefix)
                ? "/analytics"
                : "/" + _options.EndpointsRoutePrefix.Trim('/');

            if (_options.AutoMapEndpoints)
            {
                app.Map(prefix, branch =>
                {
                    branch.UseRouting();
                    branch.UseEndpoints(endpoints =>
                    {
                        endpoints.MapGet("/logs", async (
                            [AsParameters] LogQueryFilter filter,
                            IAnalyticsQueryService queryService,
                            CancellationToken ct) =>
                            Results.Ok(await queryService.GetOperationLogsAsync(filter, ct)));

                        endpoints.MapGet("/audits", async (
                            [AsParameters] CrudAuditQueryFilter filter,
                            IAnalyticsQueryService queryService,
                            CancellationToken ct) =>
                            Results.Ok(await queryService.GetCrudAuditLogsAsync(filter, ct)));

                        endpoints.MapGet("/page-events", async (
                            [AsParameters] PageEventQueryFilter filter,
                            IAnalyticsQueryService queryService,
                            CancellationToken ct) =>
                            Results.Ok(await queryService.GetPageEventsAsync(filter, ct)));

                        endpoints.MapGet("/insights/content", async (
                            string contentType,
                            string contentId,
                            string? applicationName,
                            IAnalyticsQueryService queryService,
                            CancellationToken ct) =>
                            Results.Ok(await queryService.GetContentInsightsAsync(contentType, contentId, applicationName, ct)));

                        endpoints.MapGet("/insights/growth", async (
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

                        endpoints.MapGet("/insights/top-content", async (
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

                        endpoints.MapGet("/schema", (IAnalyticsQueryService queryService) =>
                            Results.Ok(queryService.GetSchemaMetadata()));
                    });
                });
            }

            if (_options.AutoTrackRequests)
            {
                app.Use(async (context, nextMiddleware) =>
                {
                    var path = context.Request.Path.Value ?? "/";

                    if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
                        path.StartsWith("/health", StringComparison.OrdinalIgnoreCase) ||
                        path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase) ||
                        path.StartsWith("/favicon.ico", StringComparison.OrdinalIgnoreCase))
                    {
                        await nextMiddleware();
                        return;
                    }

                    var correlationId = context.Items.TryGetValue("CorrelationId", out var existing) && existing is string s && !string.IsNullOrWhiteSpace(s)
                        ? s
                        : context.Request.Headers.TryGetValue("X-Correlation-Id", out var headerVal) && !string.IsNullOrWhiteSpace(headerVal.FirstOrDefault())
                            ? headerVal.First()!
                            : Guid.NewGuid().ToString("N");

                    context.Items["CorrelationId"] = correlationId;
                    context.Response.Headers.TryAdd("X-Correlation-Id", correlationId);

                    var actorId = context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.User?.Identity?.Name;
                    var sessionId = context.Request.Headers["X-Session-Id"].FirstOrDefault();
                    var referrer = context.Request.Headers.Referer.FirstOrDefault();
                    var tracker = context.RequestServices.GetService(typeof(IPageAnalyticsTracker)) as IPageAnalyticsTracker;
                    var logService = context.RequestServices.GetService(typeof(IAppLogService)) as IAppLogService;

                    var sw = Stopwatch.StartNew();
                    try
                    {
                        await nextMiddleware();
                        sw.Stop();

                        tracker?.TrackPageEvent(new PageEventEntry(
                            EventType: HttpMethods.IsGet(context.Request.Method) ? "PageView" : "ApiRequest",
                            ContentType: "Route",
                            Path: path,
                            SessionId: sessionId,
                            ActorId: actorId,
                            Referrer: referrer,
                            DurationMs: (int)sw.Elapsed.TotalMilliseconds,
                            MetadataJson: $$"""{"method":"{{context.Request.Method}}","statusCode":{{context.Response.StatusCode}}}""",
                            CorrelationId: correlationId));
                    }
                    catch (Exception ex)
                    {
                        sw.Stop();

                        logService?.LogError(
                            category: "UnhandledException",
                            exception: ex,
                            message: $"{context.Request.Method} {path} failed with unhandled exception.",
                            metadata: new { Path = path, Method = context.Request.Method, DurationMs = sw.Elapsed.TotalMilliseconds },
                            correlationId: correlationId,
                            userId: actorId);

                        throw;
                    }
                });
            }

            next(app);
        };
    }
}
