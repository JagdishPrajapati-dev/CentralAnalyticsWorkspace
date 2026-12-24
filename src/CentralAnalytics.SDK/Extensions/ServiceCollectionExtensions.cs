using CentralAnalytics.SDK.Abstractions;
using CentralAnalytics.SDK.Configuration;
using CentralAnalytics.SDK.Data;
using CentralAnalytics.SDK.Internal;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CentralAnalytics.SDK.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddCentralAnalyticsLogging(
        this IServiceCollection services,
        Action<CentralAnalyticsOptions> configure)
        {
            services.Configure(configure);

            var tempOptions = new CentralAnalyticsOptions();
            configure(tempOptions);

            var schema = string.IsNullOrWhiteSpace(tempOptions.SchemaName) ? "analytics" : tempOptions.SchemaName;

            services.AddDbContext<AnalyticsDbContext>(dbOpt =>
                dbOpt.UseSqlServer(tempOptions.ConnectionString, sql =>
                    sql.MigrationsHistoryTable("__CentralAnalyticsMigrationsHistory", schema)));

            services.AddSingleton<BoundedLogChannel>();
            services.AddSingleton<AnalyticsBatchFlusher>();
            services.AddSingleton<IAppLogService>(sp => sp.GetRequiredService<AnalyticsBatchFlusher>());
            services.AddHostedService(sp => sp.GetRequiredService<AnalyticsBatchFlusher>());

            services.AddScoped<IAnalyticsQueryService, AnalyticsQueryService>();

            return services;
        }
    }
}