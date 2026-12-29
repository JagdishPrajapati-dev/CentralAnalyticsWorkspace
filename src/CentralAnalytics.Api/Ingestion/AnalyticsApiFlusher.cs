using CentralAnalytics.SDK.Data;
using CentralAnalytics.SDK.Data.Entities;
using CentralAnalytics.SDK.Internal;
using Microsoft.EntityFrameworkCore;
using System.Threading.Channels;

namespace CentralAnalytics.Api.Ingestion;

public sealed class AnalyticsApiFlusher : BackgroundService
{
    private readonly AnalyticsIngestionQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AnalyticsApiFlusher> _logger;

    public AnalyticsApiFlusher(
        AnalyticsIngestionQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<AnalyticsApiFlusher> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var logBatch = new List<OperationLogIngestDto>(256);
        var auditBatch = new List<CrudAuditIngestDto>(256);

        while (!stoppingToken.IsCancellationRequested)
        {
            DrainChannel(_queue.Logs, logBatch, maxBatchSize: 256);
            DrainChannel(_queue.Audits, auditBatch, maxBatchSize: 256);

            if (logBatch.Count > 0 || auditBatch.Count > 0)
            {
                await FlushAsync(logBatch, auditBatch, stoppingToken);
                logBatch.Clear();
                auditBatch.Clear();
            }
            else
            {
                await Task.Delay(TimeSpan.FromMilliseconds(500), stoppingToken);
            }
        }

        DrainChannel(_queue.Logs, logBatch, maxBatchSize: 1024);
        DrainChannel(_queue.Audits, auditBatch, maxBatchSize: 1024);
        if (logBatch.Count > 0 || auditBatch.Count > 0)
        {
            await FlushAsync(logBatch, auditBatch, CancellationToken.None);
        }
    }

    private static void DrainChannel<T>(Channel<T> channel, List<T> target, int maxBatchSize)
    {
        while (target.Count < maxBatchSize && channel.Reader.TryRead(out var item))
        {
            target.Add(item);
        }
    }

    private async Task FlushAsync(
        List<OperationLogIngestDto> logBatch,
        List<CrudAuditIngestDto> auditBatch,
        CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AnalyticsDbContext>();

            const int maxTextLength = 8_000;

            if (logBatch.Count > 0)
            {
                var entities = logBatch.Select(x => new OperationLogEntity
                {
                    Id = Guid.NewGuid(),
                    ApplicationName = x.ApplicationName,
                    Environment = x.Environment,
                    Level = x.Level,
                    Category = x.Category,
                    Message = SecretRedactor.RedactAndCap(x.Message, maxTextLength),
                    Exception = x.Exception is null ? null : SecretRedactor.RedactAndCap(x.Exception, maxTextLength),
                    CorrelationId = x.CorrelationId,
                    Source = x.Source ?? "ApiIngest",
                    MetadataJson = x.MetadataJson is null ? null : SecretRedactor.RedactAndCap(x.MetadataJson, maxTextLength),
                    TimestampUtc = x.TimestampUtc ?? DateTime.UtcNow
                });
                await db.Set<OperationLogEntity>().AddRangeAsync(entities, ct);
            }

            if (auditBatch.Count > 0)
            {
                var audits = auditBatch.Select(x => new CrudAuditLogEntity
                {
                    Id = Guid.NewGuid(),
                    ApplicationName = x.ApplicationName,
                    EntityName = x.EntityName,
                    Operation = x.Operation,
                    RecordId = x.RecordId,
                    ActorId = x.ActorId,
                    CorrelationId = x.CorrelationId,
                    ChangesJson = x.ChangesJson is null ? null : SecretRedactor.RedactAndCap(x.ChangesJson, maxTextLength),
                    TimestampUtc = x.TimestampUtc ?? DateTime.UtcNow
                });
                await db.Set<CrudAuditLogEntity>().AddRangeAsync(audits, ct);
            }

            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to flush {LogCount} logs and {AuditCount} audits to SQL Server.",
                logBatch.Count, auditBatch.Count);
        }
    }
}