using System;
using System.Collections.Generic;
using System.Text;

namespace CentralAnalytics.SDK.Logging
{
    public interface IAnalyticsLogSink
    {
        bool TryEnqueue(AnalyticsLogEntry entry);
    }

    public sealed record AnalyticsLogEntry(
        string Category,
        string Level,
        string Message,
        string? Exception,
        string? CorrelationId,
        string? Source,
        string? MetadataJson,
        DateTime TimestampUtc);
}
