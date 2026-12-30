using System.Collections.Concurrent;
using System.Text.Json;
using CentralAnalytics.SDK.Configuration;
using CentralAnalytics.SDK.Data.Entities;
using CentralAnalytics.SDK.Ingestion;
using CentralAnalytics.SDK.Internal;
using CentralAnalytics.SDK.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace CentralAnalytics.SDK.Auditing;

internal sealed class AnalyticsAuditSaveChangesInterceptor
    : SaveChangesInterceptor
{
    private readonly SdkIngestionQueue _queue;
    private readonly CentralAnalyticsOptions _options;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private readonly ConcurrentDictionary<Guid, List<PendingAudit>>
        _pending = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false
    };

    public AnalyticsAuditSaveChangesInterceptor(
        SdkIngestionQueue queue,
        CentralAnalyticsOptions options,
        IHttpContextAccessor httpContextAccessor)
    {
        _queue = queue;
        _options = options;
        _httpContextAccessor = httpContextAccessor;
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        CaptureChanges(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        CaptureChanges(eventData.Context);

        return base.SavingChangesAsync(
            eventData,
            result,
            cancellationToken);
    }

    public override int SavedChanges(
        SaveChangesCompletedEventData eventData,
        int result)
    {
        PublishChanges(eventData.Context);

        return base.SavedChanges(eventData, result);
    }

    public override ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        PublishChanges(eventData.Context);

        return base.SavedChangesAsync(
            eventData,
            result,
            cancellationToken);
    }

    public override void SaveChangesFailed(
        DbContextErrorEventData eventData)
    {
        RemovePending(eventData.Context);

        base.SaveChangesFailed(eventData);
    }

    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        RemovePending(eventData.Context);

        return base.SaveChangesFailedAsync(
            eventData,
            cancellationToken);
    }

    private void CaptureChanges(DbContext? context)
    {
        if (!_options.EnableCrudAuditing || context == null)
            return;

        if (context is CentralAnalytics.SDK.Data.AnalyticsDbContext)
            return;

        context.ChangeTracker.DetectChanges();

        var changes = new List<PendingAudit>();

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State is not (
                EntityState.Added or
                EntityState.Modified or
                EntityState.Deleted))
            {
                continue;
            }

            if (entry.Metadata.IsOwned())
                continue;

            var operation = entry.State switch
            {
                EntityState.Added => "Added",
                EntityState.Modified => "Modified",
                EntityState.Deleted => "Deleted",
                _ => null
            };

            if (operation == null)
                continue;

            var values = new Dictionary<string, object?>(
                StringComparer.OrdinalIgnoreCase);

            foreach (var property in entry.Properties)
            {
                if (IsExcluded(property.Metadata.Name))
                    continue;

                if (entry.State == EntityState.Modified &&
                    !property.IsModified)
                    continue;

                if (entry.State == EntityState.Modified)
                {
                    values[property.Metadata.Name] = new
                    {
                        OldValue = property.OriginalValue,
                        NewValue = property.CurrentValue
                    };
                }
                else if (entry.State == EntityState.Added)
                {
                    values[property.Metadata.Name] =
                        property.CurrentValue;
                }
                else
                {
                    values[property.Metadata.Name] =
                        property.OriginalValue;
                }
            }

            var keyProperties = entry.Metadata.FindPrimaryKey()?.Properties;

            if (keyProperties == null || keyProperties.Count == 0)
                continue;

            changes.Add(new PendingAudit(
                entry,
                operation,
                values));
        }

        if (changes.Count > 0)
        {
            _pending[context.ContextId.InstanceId] = changes;
        }
    }

    private void PublishChanges(DbContext? context)
    {
        if (context == null)
            return;

        if (!_pending.TryRemove(
            context.ContextId.InstanceId,
            out var changes))
            return;

        var httpContext = _httpContextAccessor.HttpContext;
        var reqScope = RequestLogContext.Current;

        var actorId =
            httpContext?.User?.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? httpContext?.User?.FindFirst("sub")?.Value
            ?? httpContext?.User?.Identity?.Name
            ?? reqScope?.UserId;

        var correlationId =
            reqScope?.CorrelationId
            ?? AnalyticsCorrelationContext.Current
            ?? (httpContext?.Items.TryGetValue("CorrelationId", out var itemVal) == true ? itemVal?.ToString() : null)
            ?? httpContext?.Request.Headers["X-Correlation-Id"].FirstOrDefault();

        var maxTextLength = _options.MaxTextLength > 0 ? _options.MaxTextLength : 8_000;

        foreach (var change in changes)
        {
            try
            {
                var primaryKey = change.Entry.Metadata.FindPrimaryKey();

                if (primaryKey == null)
                    continue;

                var recordId = string.Join(
                    ",",
                    primaryKey.Properties.Select(
                        p =>
                        {
                            var prop = change.Entry.Property(p.Name);
                            return (change.Operation == "Deleted" ? prop.OriginalValue : prop.CurrentValue ?? prop.OriginalValue)?.ToString();
                        }
                    ));

                var rawJson = JsonSerializer.Serialize(change.Values, JsonOptions);

                var audit = new CrudAuditLogEntity
                {
                    Id = Guid.NewGuid(),
                    ApplicationName = _options.ApplicationName,
                    EntityName = change.Entry.Metadata.ClrType.Name,
                    Operation = change.Operation,
                    RecordId = recordId,
                    ActorId = actorId,
                    CorrelationId = correlationId,
                    ChangesJson = SecretRedactor.RedactAndCap(rawJson, maxTextLength),
                    Timestamp = DateTime.UtcNow
                };

                if (!_queue.TryEnqueueAudit(audit))
                {
                    // Audit data must not disappear silently.
                    // Record this diagnostic for monitoring.
                    System.Diagnostics.Trace.TraceError(
                        "CentralAnalytics audit queue is full. " +
                        "Entity: {0}, Operation: {1}, RecordId: {2}",
                        audit.EntityName,
                        audit.Operation,
                        audit.RecordId);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(
                    "CentralAnalytics audit publishing failed: {0}",
                    ex.Message);
            }
        }
    }

    private bool IsExcluded(string propertyName)
    {
        return _options.ExcludedAuditProperties.Any(
            x => string.Equals(
                x,
                propertyName,
                StringComparison.OrdinalIgnoreCase));
    }

    private void RemovePending(DbContext? context)
    {
        if (context != null)
        {
            _pending.TryRemove(context.ContextId.InstanceId, out _);
        }
    }

    private sealed record PendingAudit(
        EntityEntry Entry,
        string Operation,
        Dictionary<string, object?> Values);
}
