using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CentralAnalytics.SDK.Data;

internal sealed class AnalyticsSchemaBootstrapper : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly string _schemaName;
    private readonly ILogger<AnalyticsSchemaBootstrapper> _logger;

    public AnalyticsSchemaBootstrapper(
        IServiceScopeFactory scopeFactory,
        string schemaName,
        ILogger<AnalyticsSchemaBootstrapper> logger)
    {
        _scopeFactory = scopeFactory;
        _schemaName = string.IsNullOrWhiteSpace(schemaName) ? "analytics" : schemaName;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AnalyticsDbContext>();

            var sql = $@"
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = '{_schemaName}')
    EXEC('CREATE SCHEMA [{_schemaName}]');

IF OBJECT_ID(N'[{_schemaName}].[PageEvents]', N'U') IS NULL
BEGIN
    CREATE TABLE [{_schemaName}].[PageEvents]
    (
        [Id]              BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ApplicationName] NVARCHAR(128)      NOT NULL,
        [EventType]       NVARCHAR(64)       NOT NULL,
        [ContentType]     NVARCHAR(64)       NOT NULL,
        [Path]            NVARCHAR(512)      NOT NULL,
        [ContentId]       NVARCHAR(128)      NULL,
        [SessionId]       NVARCHAR(128)      NULL,
        [ActorId]         NVARCHAR(128)      NULL,
        [Referrer]        NVARCHAR(512)      NULL,
        [DurationMs]      INT                NULL,
        [MetadataJson]    NVARCHAR(MAX)      NULL,
        [CorrelationId]   NVARCHAR(128)      NULL,
        [TimestampUtc]    DATETIMEOFFSET(7)  NOT NULL
    );

    CREATE INDEX [IX_PageEvents_Content_Event_Time]
        ON [{_schemaName}].[PageEvents] ([ContentType], [EventType], [TimestampUtc]);
END";

            await db.Database.ExecuteSqlRawAsync(sql, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to ensure CentralAnalytics tables exist in schema '{Schema}'.",
                _schemaName);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}