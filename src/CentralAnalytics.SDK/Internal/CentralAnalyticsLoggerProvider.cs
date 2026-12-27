using System.Collections.Concurrent;
using System.Diagnostics;
using CentralAnalytics.SDK.Abstractions;
using Microsoft.Extensions.Logging;

namespace CentralAnalytics.SDK.Internal;

internal sealed class CentralAnalyticsLoggerProvider : ILoggerProvider
{
    private readonly BoundedLogChannel _channel;
    private readonly ConcurrentDictionary<string, CentralAnalyticsLogger> _loggers = new();

    public CentralAnalyticsLoggerProvider(BoundedLogChannel channel)
    {
        _channel = channel;
    }

    public ILogger CreateLogger(string categoryName)
        => _loggers.GetOrAdd(categoryName, name => new CentralAnalyticsLogger(name, _channel));

    public void Dispose() => _loggers.Clear();

    private sealed class CentralAnalyticsLogger : ILogger
    {
        private readonly string _category;
        private readonly BoundedLogChannel _channel;
        private readonly bool _isExcluded;

        public CentralAnalyticsLogger(string category, BoundedLogChannel channel)
        {
            _category = category;
            _channel = channel;
            // Avoid recursive logging loops from SDK or EF Core internals
            _isExcluded = category.StartsWith("CentralAnalytics.SDK", StringComparison.OrdinalIgnoreCase)
                          || category.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.OrdinalIgnoreCase);
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel)
            => !_isExcluded && logLevel >= LogLevel.Information && logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
                return;

            var message = formatter(state, exception);
            var correlationId = Activity.Current?.TraceId.ToString();

            _channel.TryEnqueue(new LogEntry(
                Level: logLevel.ToString(),
                Category: _category,
                Message: message,
                Source: "ILogger",
                Exception: exception?.ToString(),
                CorrelationId: correlationId));
        }
    }
}
