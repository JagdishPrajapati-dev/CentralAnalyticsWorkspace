using CentralAnalytics.SDK.Configuration;
using CentralAnalytics.SDK.Data;
using CentralAnalytics.SDK.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CentralAnalytics.SDK.Internal;

internal sealed class AnalyticsRollupHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CentralAnalyticsOptions _options;
    private readonly ILogger<AnalyticsRollupHostedService> _logger;

    public AnalyticsRollupHostedService(
        IServiceScopeFactory scopeFactory,
        IOptions<CentralAnalyticsOptions> options,
        ILogger<AnalyticsRollupHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromMinutes(Math.Max(1, _options.RollupIntervalMinutes));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(interval, stoppingToken);
                await ComputeDailyRollupsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "CentralAnalytics daily rollup failed; host app remains unaffected.");
            }
        }
    }

    private async Task ComputeDailyRollupsAsync(CancellationToken ct)
    {
        var todayUtc = DateTime.UtcNow.Date;
        var windowStart = todayUtc.AddDays(-1);
        var windowEnd = todayUtc.AddDays(1);

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AnalyticsDbContext>();

        var grouped = await db.AnalyticsEvents
            .AsNoTracking()
            .Where(e => e.ApplicationName == _options.ApplicationName &&
                        e.TimestampUtc >= windowStart &&
                        e.TimestampUtc < windowEnd)
            .GroupBy(e => new { Date = e.TimestampUtc.Date, e.EventName, e.Category })
            .Select(g => new
            {
                g.Key.Date,
                g.Key.EventName,
                g.Key.Category,
                EventCount = g.LongCount(),
                UniqueUsers = g.Where(x => x.UserId != null).Select(x => x.UserId).Distinct().LongCount(),
                UniqueSessions = g.Where(x => x.SessionId != null).Select(x => x.SessionId).Distinct().LongCount(),
                TotalNumericValue = g.Sum(x => x.NumericValue ?? 0m),
                AvgDurationMs = g.Average(x => x.DurationMs ?? 0d)
            })
            .ToListAsync(ct);

        if (grouped.Count == 0)
            return;

        var existing = await db.AnalyticsDailyRollups
            .Where(r => r.ApplicationName == _options.ApplicationName &&
                        r.DateUtc >= windowStart &&
                        r.DateUtc < windowEnd)
            .ToListAsync(ct);

        var existingMap = existing.ToDictionary(r => (r.DateUtc, r.EventName, r.Category));
        var now = DateTime.UtcNow;

        foreach (var row in grouped)
        {
            var key = (row.Date, row.EventName, row.Category);
            if (existingMap.TryGetValue(key, out var target))
            {
                target.EventCount = row.EventCount;
                target.UniqueUsers = row.UniqueUsers;
                target.UniqueSessions = row.UniqueSessions;
                target.TotalNumericValue = row.TotalNumericValue;
                target.AvgDurationMs = row.AvgDurationMs;
                target.LastUpdatedUtc = now;
            }
            else
            {
                db.AnalyticsDailyRollups.Add(new AnalyticsDailyRollupEntity
                {
                    Id = Guid.NewGuid(),
                    ApplicationName = _options.ApplicationName,
                    DateUtc = row.Date,
                    EventName = row.EventName,
                    Category = row.Category,
                    EventCount = row.EventCount,
                    UniqueUsers = row.UniqueUsers,
                    UniqueSessions = row.UniqueSessions,
                    TotalNumericValue = row.TotalNumericValue,
                    AvgDurationMs = row.AvgDurationMs,
                    LastUpdatedUtc = now
                });
            }
        }

        await db.SaveChangesAsync(ct);
    }
}
