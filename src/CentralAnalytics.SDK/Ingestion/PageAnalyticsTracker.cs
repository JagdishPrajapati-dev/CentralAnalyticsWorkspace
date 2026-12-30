using CentralAnalytics.SDK.Abstractions;
using CentralAnalytics.SDK.Configuration;
using CentralAnalytics.SDK.Entities;
using CentralAnalytics.SDK.Internal;

namespace CentralAnalytics.SDK.Ingestion;

internal sealed class PageAnalyticsTracker : IPageAnalyticsTracker
{
    private readonly SdkIngestionQueue _queue;
    private readonly string _applicationName;
    private readonly int _maxTextLength;

    public PageAnalyticsTracker(
        SdkIngestionQueue queue,
        CentralAnalyticsOptions options)
    {
        _queue = queue;
        _applicationName = string.IsNullOrWhiteSpace(options.ApplicationName)
            ? "CentralAnalytics.SDK"
            : options.ApplicationName;
        _maxTextLength = options.MaxTextLength > 0 ? options.MaxTextLength : 8_000;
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
            MetadataJson = string.IsNullOrWhiteSpace(entry.MetadataJson)
                ? entry.MetadataJson
                : SecretRedactor.RedactAndCap(entry.MetadataJson, _maxTextLength),
            CorrelationId = entry.CorrelationId,
            TimestampUtc = DateTimeOffset.UtcNow
        };

        _queue.PageEvents.Writer.TryWrite(entity);
    }
}
