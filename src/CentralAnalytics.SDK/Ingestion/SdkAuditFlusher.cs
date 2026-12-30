
using CentralAnalytics.SDK.Configuration;
using CentralAnalytics.SDK.Data;
using CentralAnalytics.SDK.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CentralAnalytics.SDK.Ingestion;

internal sealed class SdkAuditFlusher : BackgroundService
{
    private readonly SdkIngestionQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CentralAnalyticsOptions _options;
    private readonly ILogger<SdkAuditFlusher> _logger;

    public SdkAuditFlusher(
        SdkIngestionQueue queue,
        IServiceScopeFactory scopeFactory,
        CentralAnalyticsOptions options,
        ILogger<SdkAuditFlusher> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(
            _options.FlushIntervalSeconds > 0
                ? _options.FlushIntervalSeconds
                : 2);

        using var timer = new PeriodicTimer(interval);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await FlushBatchAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
    }

    public override async Task StopAsync(
        CancellationToken cancellationToken)
    {
        _queue.AuditEvents.Writer.TryComplete();

        await FlushAllRemainingAsync(cancellationToken);

        await base.StopAsync(cancellationToken);
    }

    private async Task FlushBatchAsync(
        CancellationToken cancellationToken)
    {
        var batchSize = _options.BatchSize > 0
            ? _options.BatchSize
            : 100;

        var batch = new List<CrudAuditLogEntity>(batchSize);

        while (batch.Count < batchSize &&
               _queue.AuditEvents.Reader.TryRead(out var item))
        {
            batch.Add(item);
        }

        if (batch.Count > 0)
        {
            await PersistBatchAsync(batch, cancellationToken);
        }
    }

    private async Task FlushAllRemainingAsync(
        CancellationToken cancellationToken)
    {
        while (true)
        {
            var batch = new List<CrudAuditLogEntity>(
                _options.BatchSize > 0 ? _options.BatchSize : 100);

            while (batch.Count < batch.Capacity &&
                   _queue.AuditEvents.Reader.TryRead(out var item))
            {
                batch.Add(item);
            }

            if (batch.Count == 0)
                break;

            await PersistBatchAsync(batch, cancellationToken);
        }
    }

    private async Task PersistBatchAsync(
        List<CrudAuditLogEntity> batch,
        CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<AnalyticsDbContext>();

            await db.CrudAuditLogs.AddRangeAsync(
                batch,
                cancellationToken);

            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to persist {Count} CRUD audit records.",
                batch.Count);

            // Do not silently claim these records were persisted.
            // A durable retry/outbox mechanism is recommended for production.
        }
    }
}
