using CentralAnalytics.SDK.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Options;

namespace CentralAnalytics.SDK.Data;

public sealed class DesignTimeAnalyticsDbContextFactory : IDesignTimeDbContextFactory<AnalyticsDbContext>
{
    public AnalyticsDbContext CreateDbContext(string[] args)
    {
        var connectionString =
    GetArgValue(args, "--connection-string")
    ?? Environment.GetEnvironmentVariable("CENTRALANALYTICS_CONNECTION_STRING")
    ?? Environment.GetEnvironmentVariable("ConnectionStrings__CentralAnalytics")
    ?? throw new InvalidOperationException(
        "Pass --connection-string or set CENTRALANALYTICS_CONNECTION_STRING for design-time DbContext creation.");

        var schemaName =
            GetArgValue(args, "--schema")
            ?? Environment.GetEnvironmentVariable("CentralAnalytics__SchemaName")
            ?? "analytics";

        var options = new CentralAnalyticsOptions
        {
            ConnectionString = connectionString,
            SchemaName = schemaName
        };

        var dbOptions = new DbContextOptionsBuilder<AnalyticsDbContext>()
            .UseSqlServer(options.ConnectionString, sql =>
                sql.MigrationsHistoryTable("__CentralAnalyticsMigrationsHistory", options.SchemaName))
            .Options;

        return new AnalyticsDbContext(dbOptions, Options.Create(options));
    }

    private static string? GetArgValue(string[] args, string name)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                return args[i + 1];
        }
        return null;
    }
}