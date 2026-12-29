using System.Text.Json;
using CentralAnalytics.SDK.Abstractions;
using CentralAnalytics.SDK.Configuration;
using CentralAnalytics.SDK.Data;
using CentralAnalytics.SDK.Data.Entities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CentralAnalytics.SDK.Internal;

internal sealed class AnalyticsBatchFlusher : BackgroundService, IAppLogService
{
    private readonly BoundedLogChannel _channel;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CentralAnalyticsOptions _options;
    private readonly ILogger<AnalyticsBatchFlusher> _logger;

    public AnalyticsBatchFlusher(
        BoundedLogChannel channel,
        IServiceScopeFactory scopeFactory,
        IOptions<CentralAnalyticsOptions> options,
        ILogger<AnalyticsBatchFlusher> logger)
    {
        _channel = channel;
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    public bool Log(string level, string category, string message, object? metadata = null, string? correlationId = null, string? userId = null)
        => _channel.TryEnqueue(new LogEntry(
            Level: level,
            Category: category,
            Message: message,
            Source: "Manual",
            CorrelationId: correlationId,
            UserId: userId,
            MetadataJson: SerializeSafe(metadata)));

    public bool LogError(string category, Exception exception, string? message = null, object? metadata = null, string? correlationId = null, string? userId = null)
        => _channel.TryEnqueue(new LogEntry(
            Level: "Error",
            Category: category,
            Message: message ?? exception.Message,
            Source: "Manual",
            Exception: exception.ToString(),
            CorrelationId: correlationId,
            UserId: userId,
            MetadataJson: SerializeSafe(metadata)));

    public bool LogCrud(string entityName, CrudOperation operation, string? recordId, string? actorId = null, object? changes = null, string? correlationId = null)
        => _channel.TryEnqueue(new CrudAuditEntry(
            EntityName: entityName,
            Operation: operation,
            RecordId: recordId,
            ActorId: actorId,
            CorrelationId: correlationId,
            ChangesJson: SerializeSafe(changes)));

    public bool TrackEvent(
        string eventName,
        string category = "General",
        string? entityType = null,
        string? entityId = null,
        string? path = null,
        string? httpMethod = null,
        int? statusCode = null,
        double? durationMs = null,
        string? referrer = null,
        string? userId = null,
        string? sessionId = null,
        string? correlationId = null,
        decimal? numericValue = null,
        string? currency = null,
        object? properties = null)
        => _channel.TryEnqueue(new AnalyticsEventEntry(
            EventName: eventName,
            Category: category,
            EntityType: entityType,
            EntityId: entityId,
            Path: path,
            HttpMethod: httpMethod,
            StatusCode: statusCode,
            DurationMs: durationMs,
            Referrer: referrer,
            UserId: userId,
            SessionId: sessionId,
            CorrelationId: correlationId,
            NumericValue: numericValue,
            Currency: currency,
            PropertiesJson: SerializeSafe(properties)));

    public bool TrackPageView(
        string path,
        string? entityType = null,
        string? entityId = null,
        string? referrer = null,
        string? userId = null,
        string? sessionId = null,
        string? correlationId = null,
        double? durationMs = null,
        object? properties = null)
        => TrackEvent(
            eventName: "page_view",
            category: "Navigation",
            entityType: entityType,
            entityId: entityId,
            path: path,
            httpMethod: "GET",
            statusCode: 200,
            durationMs: durationMs,
            referrer: referrer,
            userId: userId,
            sessionId: sessionId,
            correlationId: correlationId,
            properties: properties);

    private static string? SerializeSafe(object? value)
    {
        if (value is null)
            return null;
        if (value is string s)
            return s;
        return JsonSerializer.Serialize(value);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var logs = new List<OperationLogEntity>(_options.BatchSize);
        var audits = new List<CrudAuditLogEntity>(_options.BatchSize);
        var events = new List<AnalyticsEventEntity>(_options.BatchSize);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (await _channel.Channel.Reader.WaitToReadAsync(stoppingToken))
                {
                    using var timerCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                    timerCts.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, _options.FlushIntervalSeconds)));

                    DrainAvailable(logs, audits, events);

                    try
                    {
                        while ((logs.Count + audits.Count + events.Count) < _options.BatchSize &&
                               await _channel.Channel.Reader.WaitToReadAsync(timerCts.Token))
                        {
                            DrainAvailable(logs, audits, events);
                        }
                    }
                    catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
                    {
                        // Flush interval reached
                    }

                    await FlushAsync(logs, audits, events, CancellationToken.None);
                    logs.Clear();
                    audits.Clear();
                    events.Clear();
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "CentralAnalytics flush failed; host app remains unaffected.");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }

        DrainAvailable(logs, audits, events);
        await FlushAsync(logs, audits, events, CancellationToken.None);
    }

    private void DrainAvailable(
        List<OperationLogEntity> logs,
        List<CrudAuditLogEntity> audits,
        List<AnalyticsEventEntity> events)
    {
        var now = DateTime.UtcNow;

        while ((logs.Count + audits.Count + events.Count) < _options.BatchSize &&
               _channel.Channel.Reader.TryRead(out var item))
        {
            switch (item)
            {
                case LogEntry log:
                    logs.Add(new OperationLogEntity
                    {
                        Id = Guid.NewGuid(),
                        ApplicationName = _options.ApplicationName,
                        Environment = _options.Environment,
                        Level = log.Level,
                        Category = log.Category,
                        Message = SecretRedactor.RedactAndCap(log.Message, _options.MaxTextLength),
                        Exception = log.Exception is null ? null : SecretRedactor.RedactAndCap(log.Exception, _options.MaxTextLength),
                        CorrelationId = log.CorrelationId,
                        RequestPath = log.RequestPath,
                        StatusCode = log.StatusCode,
                        UserId = log.UserId,
                        Source = log.Source,
                        MetadataJson = log.MetadataJson is null ? null : SecretRedactor.RedactAndCap(log.MetadataJson, _options.MaxTextLength),
                        TimestampUtc = now
                    });
                    break;

                case CrudAuditEntry audit:
                    audits.Add(new CrudAuditLogEntity
                    {
                        Id = Guid.NewGuid(),
                        ApplicationName = _options.ApplicationName,
                        EntityName = audit.EntityName,
                        Operation = audit.Operation.ToString(),
                        RecordId = audit.RecordId,
                        ActorId = audit.ActorId,
                        CorrelationId = audit.CorrelationId,
                        ChangesJson = audit.ChangesJson is null ? null : SecretRedactor.RedactAndCap(audit.ChangesJson, _options.MaxTextLength),
                        TimestampUtc = now
                    });
                    break;

                case AnalyticsEventEntry evt:
                    events.Add(new AnalyticsEventEntity
                    {
                        Id = Guid.NewGuid(),
                        ApplicationName = _options.ApplicationName,
                        Environment = _options.Environment,
                        EventName = evt.EventName,
                        Category = evt.Category,
                        EntityType = evt.EntityType,
                        EntityId = evt.EntityId,
                        Path = evt.Path,
                        HttpMethod = evt.HttpMethod,
                        StatusCode = evt.StatusCode,
                        DurationMs = evt.DurationMs,
                        Referrer = evt.Referrer,
                        UserId = evt.UserId,
                        SessionId = evt.SessionId,
                        CorrelationId = evt.CorrelationId,
                        NumericValue = evt.NumericValue,
                        Currency = evt.Currency,
                        PropertiesJson = evt.PropertiesJson is null ? null : SecretRedactor.RedactAndCap(evt.PropertiesJson, _options.MaxTextLength),
                        TimestampUtc = now
                    });
                    break;
            }
        }
    }

    private async Task FlushAsync(
        List<OperationLogEntity> logs,
        List<CrudAuditLogEntity> audits,
        List<AnalyticsEventEntity> events,
        CancellationToken ct)
    {
        if (logs.Count == 0 && audits.Count == 0 && events.Count == 0)
            return;

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AnalyticsDbContext>();

        if (logs.Count > 0)
            await db.OperationLogs.AddRangeAsync(logs, ct);

        if (audits.Count > 0)
            await db.CrudAuditLogs.AddRangeAsync(audits, ct);

        if (events.Count > 0)
            await db.AnalyticsEvents.AddRangeAsync(events, ct);

        await db.SaveChangesAsync(ct);
    }
}
