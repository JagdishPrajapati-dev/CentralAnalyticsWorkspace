using CentralAnalytics.SDK.Entities;
using CentralAnalytics.SDK.Configuration;
using System.Threading.Channels;

namespace CentralAnalytics.SDK.Ingestion;

internal sealed class SdkIngestionQueue
{
    public Channel<PageEventEntity> PageEvents { get; }

    public SdkIngestionQueue(CentralAnalyticsOptions options)
    {
        var capacity = options.ChannelCapacity > 0 ? options.ChannelCapacity : 4096;

        PageEvents = Channel.CreateBounded<PageEventEntity>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.DropWrite,
            SingleReader = true,
            SingleWriter = false
        });
    }
}