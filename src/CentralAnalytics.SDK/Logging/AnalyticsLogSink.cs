using CentralAnalytics.SDK.Abstractions;
using CentralAnalytics.SDK.Configuration;
using CentralAnalytics.SDK.Internal;
using Microsoft.Extensions.Options;

namespace CentralAnalytics.SDK.Logging;

internal sealed class AnalyticsLogSink : IAnalyticsLogSink
{
    private readonly BoundedLogChannel _channel;
    private readonly CentralAnalyticsOptions _options;

    public AnalyticsLogSink(
        BoundedLogChannel channel,
        IOptions<CentralAnalyticsOptions> options)
    {
        _channel = channel;
        _options = options.Value;
    }

    public bool TryEnqueue(AnalyticsLogEntry entry)
    {
        var logEntry = new LogEntry(
            Level: entry.Level,
            Category: entry.Category,
            Message: entry.Message,
            Source: entry.Source ?? "ILogger",
            Exception: entry.Exception,
            CorrelationId: entry.CorrelationId,
            RequestPath: null,
            StatusCode: null,
            UserId: null,
            MetadataJson: entry.MetadataJson);

        return _channel.TryEnqueue(logEntry);
    }
}