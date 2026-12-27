using CentralAnalytics.SDK.Configuration;
using CentralAnalytics.SDK.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CentralAnalytics.SDK.Internal;

internal sealed class AnalyticsMigrationHostedService : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CentralAnalyticsOptions _options;
    private readonly ILogger<AnalyticsMigrationHostedService> _logger;

    public AnalyticsMigrationHostedService(
        IServiceScopeFactory scopeFactory,
        IOptions<CentralAnalyticsOptions> options,
        ILogger<AnalyticsMigrationHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_options.EnableAutoMigrations)
            return;

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AnalyticsDbContext>();
            await db.Database.MigrateAsync(cancellationToken);
            _logger.LogInformation("CentralAnalytics auto-migrations applied successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "CentralAnalytics auto-migration failed; host app startup continues.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
