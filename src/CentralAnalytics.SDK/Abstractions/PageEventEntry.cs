using System;
using System.Collections.Generic;
using System.Text;

namespace CentralAnalytics.SDK.Abstractions;

public sealed record PageEventEntry(
    string EventType,
    string ContentType,
    string Path,
    string? ContentId = null,
    string? SessionId = null,
    string? ActorId = null,
    string? Referrer = null,
    int? DurationMs = null,
    string? MetadataJson = null,
    string? CorrelationId = null);

public interface IPageAnalyticsTracker
{
    void TrackPageEvent(PageEventEntry entry);
}
