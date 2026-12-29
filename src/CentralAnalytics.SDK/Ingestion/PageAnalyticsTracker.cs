using CentralAnalytics.SDK.Abstractions;
using CentralAnalytics.SDK.Configuration;
using CentralAnalytics.SDK.Entities;
using System.Text.RegularExpressions;

namespace CentralAnalytics.SDK.Ingestion;

internal sealed class PageAnalyticsTracker : IPageAnalyticsTracker
{
    private readonly SdkIngestionQueue _queue;
    private readonly string _applicationName;

    public PageAnalyticsTracker(
        SdkIngestionQueue queue,
        CentralAnalyticsOptions options)
    {
        _queue = queue;
        _applicationName = string.IsNullOrWhiteSpace(options.ApplicationName)
            ? "CentralAnalytics.SDK"
            : options.ApplicationName;
    }

    public void TrackPageEvent(PageEventEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.Path) || string.IsNullOrWhiteSpace(entry.EventType))
            return;

        var entity = new PageEventEntity
        {
            ApplicationName = _applicationName,
            EventType = entry.EventType.Trim(),
            ContentType = entry.ContentType.Trim(),
            Path = entry.Path.Trim(),
            ContentId = entry.ContentId,
            SessionId = entry.SessionId,
            ActorId = entry.ActorId,
            Referrer = entry.Referrer,
            DurationMs = entry.DurationMs is < 0 ? 0 : entry.DurationMs,
            MetadataJson = RedactMetadata(entry.MetadataJson),
            CorrelationId = entry.CorrelationId,
            TimestampUtc = DateTimeOffset.UtcNow
        };

        _queue.PageEvents.Writer.TryWrite(entity);
    }

    private static string? RedactMetadata(string? metadataJson)
    {
        if (string.IsNullOrWhiteSpace(metadataJson))
            return metadataJson;

        return Regex.Replace(
            metadataJson,
            "(?i)(\"(?:token|secret|password|apikey|api_key|authorization)\"\\s*:\\s*\")[^\"]*(\")",
            "$1***REDACTED***$2");
    }
}