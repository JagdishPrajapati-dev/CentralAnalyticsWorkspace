namespace CentralAnalytics.Api.Middleware;

public sealed class ApiKeyMiddleware(RequestDelegate next, IConfiguration config)
{
    private const string HeaderName = "X-Analytics-Api-Key";

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/health"))
        {
            await next(context);
            return;
        }

        var expectedKey = config["AnalyticsApi:ApiKey"];
        if (!string.IsNullOrWhiteSpace(expectedKey))
        {
            if (!context.Request.Headers.TryGetValue(HeaderName, out var provided) ||
                !string.Equals(provided.ToString(), expectedKey, StringComparison.Ordinal))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { error = "Invalid or missing API key." });
                return;
            }
        }

        await next(context);
    }
}