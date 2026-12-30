using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace CentralAnalytics.SDK.Logging;

internal sealed record RequestLogScope(
    string? CorrelationId,
    string? RequestPath,
    string? UserId,
    Func<int?>? GetStatusCode);

internal static class RequestLogContext
{
    private static readonly AsyncLocal<RequestLogScope?> CurrentScope = new();

    public static RequestLogScope? Current => CurrentScope.Value;

    public static IDisposable Push(HttpContext context, string correlationId)
    {
        var previous = CurrentScope.Value;

        CurrentScope.Value = new RequestLogScope(
            CorrelationId: correlationId,
            RequestPath: context.Request.Path.Value,
            UserId: ResolveUserId(context.User),
            GetStatusCode: () => context.Response.HasStarted ? context.Response.StatusCode : null);

        return new PopScope(previous);
    }

    public static void RefreshUser(ClaimsPrincipal? user)
    {
        var current = CurrentScope.Value;
        if (current is null || user is null)
            return;

        var resolved = ResolveUserId(user);
        if (!string.IsNullOrWhiteSpace(resolved))
        {
            CurrentScope.Value = current with { UserId = resolved };
        }
    }

    private static string? ResolveUserId(ClaimsPrincipal? user) =>
        user?.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? user?.FindFirstValue("sub")
        ?? user?.Identity?.Name;

    private sealed class PopScope(RequestLogScope? previous) : IDisposable
    {
        public void Dispose() => CurrentScope.Value = previous;
    }
}