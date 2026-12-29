using System.Threading.Channels;
using CentralAnalytics.SDK.Abstractions;
using CentralAnalytics.SDK.Configuration;
using Microsoft.Extensions.Options;

namespace CentralAnalytics.SDK.Internal;

internal sealed class BoundedLogChannel
{
    public Channel<object> Channel { get; }

    public BoundedLogChannel(IOptions<CentralAnalyticsOptions> options)
    {
        var capacity = Math.Max(100, options.Value.ChannelCapacity);
        Channel = System.Threading.Channels.Channel.CreateBounded<object>(
            new BoundedChannelOptions(capacity)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = false
            });
    }

    public bool TryEnqueue(LogEntry entry) => Channel.Writer.TryWrite(entry);
    public bool TryEnqueue(CrudAuditEntry entry) => Channel.Writer.TryWrite(entry);
    public bool TryEnqueue(AnalyticsEventEntry entry) => Channel.Writer.TryWrite(entry);
}
