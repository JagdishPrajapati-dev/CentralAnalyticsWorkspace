using CentralAnalytics.SDK.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CentralAnalytics.SDK.Extensions;

public static class AnalyticsAuditingExtensions
{
    public static DbContextOptionsBuilder AddCentralAnalyticsAuditing(
        this DbContextOptionsBuilder optionsBuilder,
        IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(optionsBuilder);
        ArgumentNullException.ThrowIfNull(serviceProvider);

        var interceptor = serviceProvider.GetRequiredService<
            AnalyticsAuditSaveChangesInterceptor>();

        optionsBuilder.AddInterceptors(interceptor);

        return optionsBuilder;
    }
}