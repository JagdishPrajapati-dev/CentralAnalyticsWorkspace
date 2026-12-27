using System.Diagnostics;
using System.Security.Claims;
using CentralAnalytics.SDK.Abstractions;
using CentralAnalytics.SDK.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace CentralAnalytics.SDK.Middleware;

public sealed class CentralAnalyticsRequestMiddleware
{
    public const string CorrelationHeaderName = "X-Correlation-Id";
    public const string SessionHeaderName = "X-Session-Id";
    public const string CorrelationItemKey = "CorrelationId";

    private readonly RequestDelegate _next;
    private readonly IAppLogService _logService;
    private readonly CentralAnalyticsOptions _options;

    public CentralAnalyticsRequestMiddleware(
        RequestDelegate next,
        IAppLogService logService,
        IOptions<CentralAnalyticsOptions> options)
    {
        _next = next;
        _logService = logService;
        _options = options.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? "/";

        // Skip excluded paths (e.g. /analytics, /health, /swagger) to prevent feedback loops
        if (_options.ExcludedRequestPaths.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
        {
            await _next(context);
            return;
        }

        var correlationId = context.Items.TryGetValue(CorrelationItemKey, out var existing) && existing is string s && !string.IsNullOrWhiteSpace(s)
            ? s
            : context.Request.Headers.TryGetValue(CorrelationHeaderName, out var headerVal) && !string.IsNullOrWhiteSpace(headerVal.FirstOrDefault())
                ? headerVal.First()!
                : Guid.NewGuid().ToString("N");

        context.Items[CorrelationItemKey] = correlationId;
        context.Response.Headers.TryAdd(CorrelationHeaderName, correlationId);

        var sessionId = context.Request.Headers.TryGetValue(SessionHeaderName, out var sessVal)
            ? sessVal.FirstOrDefault()
            : null;
        var userId = context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.User?.Identity?.Name;
        var referrer = context.Request.Headers.Referer.FirstOrDefault();

        var sw = Stopwatch.StartNew();
        try
        {
            await _next(context);
            sw.Stop();

            if (_options.CaptureHttpRequests)
            {
                _logService.TrackEvent(
                    eventName: "http_request",
                    category: "Http",
                    path: path,
                    httpMethod: context.Request.Method,
                    statusCode: context.Response.StatusCode,
                    durationMs: sw.Elapsed.TotalMilliseconds,
                    referrer: referrer,
                    userId: userId,
                    sessionId: sessionId,
                    correlationId: correlationId);
            }
        }
        catch (Exception ex)
        {
            sw.Stop();

            _logService.LogError(
                category: "UnhandledException",
                exception: ex,
                message: $"{context.Request.Method} {path} failed with unhandled exception.",
                metadata: new { Path = path, Method = context.Request.Method, DurationMs = sw.Elapsed.TotalMilliseconds },
                correlationId: correlationId,
                userId: userId);

            if (_options.CaptureHttpRequests)
            {
                _logService.TrackEvent(
                    eventName: "http_exception",
                    category: "Http",
                    path: path,
                    httpMethod: context.Request.Method,
                    statusCode: StatusCodes.Status500InternalServerError,
                    durationMs: sw.Elapsed.TotalMilliseconds,
                    referrer: referrer,
                    userId: userId,
                    sessionId: sessionId,
                    correlationId: correlationId,
                    properties: new { ExceptionType = ex.GetType().Name });
            }

            throw;
        }
    }
}
