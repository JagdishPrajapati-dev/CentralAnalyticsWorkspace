using System.Diagnostics;
using System.Security.Claims;
using CentralAnalytics.SDK.Abstractions;
using CentralAnalytics.SDK.Configuration;
using CentralAnalytics.SDK.Logging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace CentralAnalytics.SDK.Internal;

/// <summary>
/// Automatically and silently wires CentralAnalytics request tracking into the
/// host ASP.NET Core pipeline. Endpoint mapping is exposed via
/// <c>MapCentralAnalyticsEndpoints()</c> so routes stay on the host endpoint graph.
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

                    var sessionId = context.Request.Headers["X-Session-Id"].FirstOrDefault();
                    var referrer = context.Request.Headers.Referer.FirstOrDefault();
                    var tracker = context.RequestServices.GetService(typeof(IPageAnalyticsTracker)) as IPageAnalyticsTracker;
                    var logService = context.RequestServices.GetService(typeof(IAppLogService)) as IAppLogService;

                    var previousCorrelation = AnalyticsCorrelationContext.Current;
                    AnalyticsCorrelationContext.Current = correlationId;

                    var sw = Stopwatch.StartNew();
                    using (RequestLogContext.Push(context, correlationId))
                    {
                        try
                        {
                            await nextMiddleware();
                            sw.Stop();

                            RequestLogContext.RefreshUser(context.User);

                            var actorId = context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
                                ?? context.User?.FindFirstValue("sub")
                                ?? context.User?.Identity?.Name;

                            var routeId = context.Request.RouteValues.TryGetValue("id", out var idVal) ? idVal?.ToString()
                                : context.Request.RouteValues.TryGetValue("postId", out var postIdVal) ? postIdVal?.ToString()
                                : context.Request.RouteValues.TryGetValue("slug", out var slugVal) ? slugVal?.ToString()
                                : null;

                            var contentType = path.StartsWith("/api/posts", StringComparison.OrdinalIgnoreCase) && routeId is not null
                                ? "Post"
                                : path.StartsWith("/api/categories", StringComparison.OrdinalIgnoreCase) && routeId is not null
                                    ? "Category"
                                    : path.StartsWith("/api/users", StringComparison.OrdinalIgnoreCase) && routeId is not null
                                        ? "User"
                                        : "Route";

                            var eventType = ResolveEventType(context.Request.Method, path);

                            tracker?.TrackPageEvent(new PageEventEntry(
                                EventType: eventType,
                                ContentType: contentType,
                                Path: path,
                                ContentId: routeId,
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
                            RequestLogContext.RefreshUser(context.User);

                            var actorId = context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
                                ?? context.User?.FindFirstValue("sub")
                                ?? context.User?.Identity?.Name;

                            logService?.LogError(
                                category: "UnhandledException",
                                exception: ex,
                                message: $"{context.Request.Method} {path} failed with unhandled exception.",
                                metadata: new { Path = path, Method = context.Request.Method, DurationMs = sw.Elapsed.TotalMilliseconds },
                                correlationId: correlationId,
                                userId: actorId);

                            throw;
                        }
                        finally
                        {
                            AnalyticsCorrelationContext.Current = previousCorrelation;
                        }
                    }
                });
            }

            next(app);
        };
    }

    private static string ResolveEventType(string method, string path)
    {
        if (path.EndsWith("/like", StringComparison.OrdinalIgnoreCase))
            return HttpMethods.IsDelete(method) ? "Unlike" : "Like";
        if (path.EndsWith("/share", StringComparison.OrdinalIgnoreCase))
            return "Share";
        if (path.EndsWith("/save", StringComparison.OrdinalIgnoreCase))
            return "Save";
        if (path.Contains("/comments", StringComparison.OrdinalIgnoreCase) && HttpMethods.IsPost(method))
            return "Comment";

        return HttpMethods.IsGet(method) ? "PageView" : "ApiRequest";
    }
}
