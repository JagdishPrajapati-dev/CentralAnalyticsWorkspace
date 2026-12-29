using CentralAnalytics.SDK.Configuration;
using CentralAnalytics.SDK.Data;
using CentralAnalytics.SDK.Entities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CentralAnalytics.SDK.Ingestion;

internal sealed class SdkAnalyticsFlusher : BackgroundService
{
    private readonly SdkIngestionQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CentralAnalyticsOptions _options;
    private readonly ILogger<SdkAnalyticsFlusher> _logger;

    public SdkAnalyticsFlusher(
        SdkIngestionQueue queue,
        IServiceScopeFactory scopeFactory,
        CentralAnalyticsOptions options,
        ILogger<SdkAnalyticsFlusher> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalSeconds = _options.FlushIntervalSeconds > 0
            ? _options.FlushIntervalSeconds
            : 2;
        var interval = TimeSpan.FromSeconds(intervalSeconds);

        using var timer = new PeriodicTimer(interval);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await FlushBatchAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown path; final drain runs in StopAsync.
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _queue.PageEvents.Writer.TryComplete();
        await FlushAllRemainingAsync(cancellationToken);
        await base.StopAsync(cancellationToken);
    }

    private async Task FlushBatchAsync(CancellationToken cancellationToken)
    {
        var batchSize = _options.BatchSize > 0 ? _options.BatchSize : 250;
        var batch = new List<PageEventEntity>(batchSize);

        while (batch.Count < batchSize && _queue.PageEvents.Reader.TryRead(out var item))
        {
            batch.Add(item);
        }

        if (batch.Count == 0)
            return;

        await PersistBatchAsync(batch, cancellationToken);
    }

    private async Task FlushAllRemainingAsync(CancellationToken cancellationToken)
    {
        var batchSize = _options.BatchSize > 0 ? _options.BatchSize : 250;

        while (true)
        {
            var batch = new List<PageEventEntity>(batchSize);
            while (batch.Count < batchSize && _queue.PageEvents.Reader.TryRead(out var item))
            {
                batch.Add(item);
            }

            if (batch.Count == 0)
                break;

            await PersistBatchAsync(batch, cancellationToken);
        }
    }

    private async Task PersistBatchAsync(List<PageEventEntity> batch, CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AnalyticsDbContext>();

            await dbContext.PageEvents.AddRangeAsync(batch, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to flush {Count} page events to CentralAnalytics.", batch.Count);
        }
    }
}