using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CentralAnalytics.SDK.Data;

internal sealed partial class AnalyticsSchemaBootstrapper : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly string _schemaName;
    private readonly ILogger<AnalyticsSchemaBootstrapper> _logger;

    [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]*$")]
    private static partial Regex SafeIdentifierRegex();

    public AnalyticsSchemaBootstrapper(
        IServiceScopeFactory scopeFactory,
        string schemaName,
        ILogger<AnalyticsSchemaBootstrapper> logger)
    {
        _scopeFactory = scopeFactory;
        var candidate = string.IsNullOrWhiteSpace(schemaName) ? "analytics" : schemaName.Trim();
        _schemaName = SafeIdentifierRegex().IsMatch(candidate)
            ? candidate
            : throw new ArgumentException($"Invalid SQL schema name '{candidate}'.", nameof(schemaName));
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AnalyticsDbContext>();

            var sql = $@"
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'{_schemaName}')
    EXEC(N'CREATE SCHEMA [{_schemaName}]');

IF OBJECT_ID(N'[{_schemaName}].[PageEvents]', N'U') IS NULL
BEGIN
    CREATE TABLE [{_schemaName}].[PageEvents]
    (
        [Id]              BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ApplicationName] NVARCHAR(128)      NOT NULL,
        [EventType]       NVARCHAR(64)       NOT NULL,
        [ContentType]     NVARCHAR(64)       NOT NULL,
        [ContentId]       NVARCHAR(128)      NULL,
        [Path]            NVARCHAR(512)      NOT NULL,
        [SessionId]       NVARCHAR(128)      NULL,
        [ActorId]         NVARCHAR(128)      NULL,
        [Referrer]        NVARCHAR(1024)     NULL,
        [DurationMs]      INT                NULL,
        [MetadataJson]    NVARCHAR(MAX)      NULL,
        [CorrelationId]   NVARCHAR(128)      NULL,
        [TimestampUtc]    DATETIMEOFFSET(7)  NOT NULL
    );

    CREATE INDEX [IX_PageEvents_ApplicationName_ContentType_TimestampUtc]
        ON [{_schemaName}].[PageEvents] ([ApplicationName], [ContentType], [TimestampUtc]);

    CREATE INDEX [IX_PageEvents_ContentId_EventType_TimestampUtc]
        ON [{_schemaName}].[PageEvents] ([ContentId], [EventType], [TimestampUtc]);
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
