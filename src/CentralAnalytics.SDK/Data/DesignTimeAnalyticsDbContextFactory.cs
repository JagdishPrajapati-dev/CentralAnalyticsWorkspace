using CentralAnalytics.SDK.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Options;

namespace CentralAnalytics.SDK.Data;

public sealed class DesignTimeAnalyticsDbContextFactory : IDesignTimeDbContextFactory<AnalyticsDbContext>
{
    public AnalyticsDbContext CreateDbContext(string[] args)
    {
        var options = new CentralAnalyticsOptions
        {
            ConnectionString = "Server=(localdb)\\MSSQLLocalDB;Database=CentralAnalyticsTestDb;Trusted_Connection=True;TrustServerCertificate=True;",
            SchemaName = "analytics"
        };

        var dbOptions = new DbContextOptionsBuilder<AnalyticsDbContext>()
            .UseSqlServer(options.ConnectionString, sql =>
                sql.MigrationsHistoryTable("__CentralAnalyticsMigrationsHistory", options.SchemaName))
            .Options;

        return new AnalyticsDbContext(dbOptions, Options.Create(options));
    }
}