using System.Collections.Concurrent;
using System.Text.Json;
using CentralAnalytics.SDK.Internal;
using Microsoft.Extensions.Logging;

namespace CentralAnalytics.SDK.Logging;

internal sealed class AnalyticsLogger : ILogger
{
    private const int MaxMetadataLength = 4096;
    private const int MaxMessageLength = 4096;
    private const int MaxExceptionLength = 8192;

    private readonly string _category;
    private readonly IAnalyticsLogSink _sink;
    private readonly Func<string, LogLevel, bool> _filter;

    private long _droppedCount;
    private long _errorCount;

    public AnalyticsLogger(
        string category,
        IAnalyticsLogSink sink,
        Func<string, LogLevel, bool> filter)
    {
        _category = category ?? throw new ArgumentNullException(nameof(category));
        _sink = sink ?? throw new ArgumentNullException(nameof(sink));
        _filter = filter ?? throw new ArgumentNullException(nameof(filter));
    }

    public long DroppedCount => Interlocked.Read(ref _droppedCount);

    public long ErrorCount => Interlocked.Read(ref _errorCount);

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull
    {
        var correlationId = ExtractCorrelationId(state);
        if (string.IsNullOrWhiteSpace(correlationId))
        {
            return LogScope.Empty;
        }

        var previousCorrelationId = AnalyticsCorrelationContext.Current;
        AnalyticsCorrelationContext.Current = correlationId;

        return new LogScope(() =>
        {
            AnalyticsCorrelationContext.Current = previousCorrelationId;
        });
    }

    public bool IsEnabled(LogLevel logLevel) =>
        logLevel != LogLevel.None && _filter(_category, logLevel);

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel))
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(formatter);

        try
        {
            var rawMessage = formatter(state, exception);
            var redactedMessage = SecretRedactor.RedactAndCap(rawMessage, MaxMessageLength);

            var metadataJson = BuildMetadataJson(state, eventId);
            var redactedException = exception is null
                ? null
                : SecretRedactor.RedactAndCap(exception.ToString(), MaxExceptionLength);

            var correlationId =
                ExtractCorrelationId(state) ??
                AnalyticsCorrelationContext.Current;

            var entry = new AnalyticsLogEntry(
                Category: _category,
                Level: logLevel.ToString(),
                Message: redactedMessage,
                Exception: redactedException,
                CorrelationId: correlationId,
                Source: "ILogger",
                MetadataJson: metadataJson,
                TimestampUtc: DateTime.UtcNow);

            if (!_sink.TryEnqueue(entry))
            {
                Interlocked.Increment(ref _droppedCount);
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Interlocked.Increment(ref _errorCount);
            TryRecordFallbackFailure(_category, eventId, ex);
        }
    }

    private static string? BuildMetadataJson<TState>(TState state, EventId eventId)
    {
        var metadata = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        if (eventId.Id != 0 || !string.IsNullOrWhiteSpace(eventId.Name))
        {
            metadata["EventId"] = eventId.Id;
            if (!string.IsNullOrWhiteSpace(eventId.Name))
            {
                metadata["EventName"] = eventId.Name;
            }
        }

        if (state is IEnumerable<KeyValuePair<string, object?>> properties)
        {
            foreach (var property in properties)
            {
                if (string.IsNullOrWhiteSpace(property.Key) || property.Key == "{OriginalFormat}")
                {
                    continue;
                }

                metadata[property.Key] = property.Value;
            }
        }

        if (metadata.Count == 0)
        {
            return null;
        }

        var serialized = JsonSerializer.Serialize(metadata);
        return SecretRedactor.RedactAndCap(serialized, MaxMetadataLength);
    }

    private static string? ExtractCorrelationId<TState>(TState state)
    {
        if (state is IEnumerable<KeyValuePair<string, object?>> properties)
        {
            foreach (var property in properties)
            {
                if (property.Key is "CorrelationId" or "X-Correlation-Id" or "TraceId" &&
                    property.Value is not null)
                {
                    var value = property.Value.ToString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        return value;
                    }
                }
            }
        }

        return null;
    }

    private static void TryRecordFallbackFailure(string category, EventId eventId, Exception ex)
    {
        var diagnostic = $"[{DateTime.UtcNow:O}] AnalyticsLogger failure in '{category}' (EventId={eventId.Id}): {ex.GetType().Name}: {ex.Message}";
        var safeDiagnostic = SecretRedactor.RedactAndCap(diagnostic, 1024);
        DiagnosticRingBuffer.Record(safeDiagnostic);
    }

    private sealed class LogScope : IDisposable
    {
        public static readonly LogScope Empty = new(static () => { });

        private readonly Action _onDispose;
        private int _disposed;

        public LogScope(Action onDispose) => _onDispose = onDispose;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                _onDispose();
            }
        }
    }

    internal static class DiagnosticRingBuffer
    {
        private const int MaxEntries = 128;
        private static readonly ConcurrentQueue<string> _entries = new();

        public static void Record(string entry)
        {
            _entries.Enqueue(entry);
            while (_entries.Count > MaxEntries && _entries.TryDequeue(out _))
            {
            }
        }

        public static IReadOnlyList<string> Snapshot() => _entries.ToArray();
    }
}