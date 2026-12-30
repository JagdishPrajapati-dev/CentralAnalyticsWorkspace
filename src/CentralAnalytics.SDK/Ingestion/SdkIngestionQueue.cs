
using CentralAnalytics.SDK.Configuration;
using CentralAnalytics.SDK.Entities;
using CentralAnalytics.SDK.Data.Entities;
using System.Threading.Channels;

namespace CentralAnalytics.SDK.Ingestion;

internal sealed class SdkIngestionQueue
{
    public Channel<PageEventEntity> PageEvents { get; }

    public Channel<CrudAuditLogEntity> AuditEvents { get; }

    public SdkIngestionQueue(CentralAnalyticsOptions options)
    {
        var capacity = options.ChannelCapacity > 0
            ? options.ChannelCapacity
            : 4096;

        PageEvents = Channel.CreateBounded<PageEventEntity>(
            new BoundedChannelOptions(capacity)
            {
                FullMode = BoundedChannelFullMode.DropWrite,
                SingleReader = true,
                SingleWriter = false
            });

        AuditEvents = Channel.CreateBounded<CrudAuditLogEntity>(
            new BoundedChannelOptions(capacity)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = false
            });
    }

    public bool TryEnqueueAudit(CrudAuditLogEntity audit)
    {
        return AuditEvents.Writer.TryWrite(audit);
    }
}
