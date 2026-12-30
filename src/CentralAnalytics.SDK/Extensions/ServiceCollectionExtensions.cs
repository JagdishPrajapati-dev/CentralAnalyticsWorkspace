using CentralAnalytics.SDK.Abstractions;
using CentralAnalytics.SDK.Configuration;
using CentralAnalytics.SDK.Data;
using CentralAnalytics.SDK.Ingestion;
using CentralAnalytics.SDK.Internal;
using CentralAnalytics.SDK.Logging;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using CentralAnalytics.SDK.Auditing;
using Microsoft.AspNetCore.Http;

namespace CentralAnalytics.SDK.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddCentralAnalyticsLogging(
            this IServiceCollection services,
            Action<Configuration.CentralAnalyticsOptions> configure)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configure);

            services.Configure(configure);

            var tempOptions = new Configuration.CentralAnalyticsOptions();
            configure(tempOptions);

            if (string.IsNullOrWhiteSpace(tempOptions.ConnectionString))
            {
                throw new ArgumentException(
                    "CentralAnalyticsOptions.ConnectionString is required.",
                    nameof(configure));
            }

            var schema = string.IsNullOrWhiteSpace(tempOptions.SchemaName) ? "analytics" : tempOptions.SchemaName;

            services.AddDbContext<AnalyticsDbContext>(dbOpt =>
                dbOpt.UseSqlServer(tempOptions.ConnectionString, sql =>
                    sql.MigrationsHistoryTable("__CentralAnalyticsMigrationsHistory", schema)));

            // Existing logging pipeline
            services.AddSingleton<BoundedLogChannel>();
            services.AddSingleton<AnalyticsBatchFlusher>();
            services.AddSingleton<IAppLogService>(sp => sp.GetRequiredService<AnalyticsBatchFlusher>());
            services.AddHostedService(sp => sp.GetRequiredService<AnalyticsBatchFlusher>());
            services.AddScoped<IAnalyticsQueryService, AnalyticsQueryService>();

            if (tempOptions.CaptureILogger)
            {
                services.AddSingleton<IAnalyticsLogSink, AnalyticsLogSink>();
                services.AddSingleton<ILoggerProvider, AnalyticsLoggerProvider>();
            }

            // Added: page-event queue, tracker, and background flusher
            services.AddSingleton(tempOptions);
            services.AddSingleton<SdkIngestionQueue>();
            services.AddSingleton<IPageAnalyticsTracker, PageAnalyticsTracker>();
            services.AddHostedService<SdkAnalyticsFlusher>();

            services.AddHostedService(sp => new AnalyticsSchemaBootstrapper(
            sp.GetRequiredService<IServiceScopeFactory>(),
            schema,
            sp.GetRequiredService<ILogger<AnalyticsSchemaBootstrapper>>()));

            services.AddTransient<IStartupFilter, CentralAnalyticsStartupFilter>();

            services.AddHttpContextAccessor();

            services.AddSingleton<AnalyticsAuditSaveChangesInterceptor>();
            services.AddHostedService<SdkAuditFlusher>();

            return services;
        }
    }
}