using CentralAnalytics.SDK.Configuration;
using CentralAnalytics.SDK.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CentralAnalytics.SDK.Internal;

internal sealed class AnalyticsRetentionHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CentralAnalyticsOptions _options;
    private readonly ILogger<AnalyticsRetentionHostedService> _logger;

    public AnalyticsRetentionHostedService(
        IServiceScopeFactory scopeFactory,
        IOptions<CentralAnalyticsOptions> options,
        ILogger<AnalyticsRetentionHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromHours(Math.Max(1, _options.RetentionCheckIntervalHours));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(interval, stoppingToken);
                await CleanupOldDataAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "CentralAnalytics retention cleanup failed; host app remains unaffected.");
            }
        }
    }

    private async Task CleanupOldDataAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AnalyticsDbContext>();

        if (_options.LogRetentionDays > 0)
        {
            var logCutoff = DateTime.UtcNow.AddDays(-_options.LogRetentionDays);
            await db.OperationLogs
                .Where(x => x.ApplicationName == _options.ApplicationName && x.TimestampUtc < logCutoff)
                .ExecuteDeleteAsync(ct);

            await db.CrudAuditLogs
                .Where(x => x.ApplicationName == _options.ApplicationName && x.TimestampUtc < logCutoff)
                .ExecuteDeleteAsync(ct);
        }

        if (_options.EventRetentionDays > 0)
        {
            var eventCutoff = DateTime.UtcNow.AddDays(-_options.EventRetentionDays);
            await db.AnalyticsEvents
                .Where(x => x.ApplicationName == _options.ApplicationName && x.TimestampUtc < eventCutoff)
                .ExecuteDeleteAsync(ct);
        }
    }
}
