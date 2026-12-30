using CentralAnalytics.SDK.Abstractions;
using CentralAnalytics.SDK.Configuration;
using CentralAnalytics.SDK.Internal;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CentralAnalytics.SDK.Extensions;

public static class CentralAnalyticsEndpointRouteBuilderExtensions
{
    public static IEndpointRouteBuilder MapCentralAnalyticsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var options = endpoints.ServiceProvider
            .GetService<IOptions<CentralAnalyticsOptions>>()?.Value
            ?? new CentralAnalyticsOptions();

        if (!options.AutoMapEndpoints)
            return endpoints;

        var prefix = string.IsNullOrWhiteSpace(options.EndpointsRoutePrefix)
            ? "/analytics"
            : "/" + options.EndpointsRoutePrefix.Trim('/');

        var group = endpoints.MapGroup(prefix)
            .WithTags("Analytics");

        group.MapGet("/logs", async (
            [AsParameters] LogQueryFilter filter,
            IAnalyticsQueryService queryService,
            CancellationToken ct) =>
            Results.Ok(await queryService.GetOperationLogsAsync(filter, ct)));

        group.MapGet("/audits", async (
            [AsParameters] CrudAuditQueryFilter filter,
            IAnalyticsQueryService queryService,
            CancellationToken ct) =>
            Results.Ok(await queryService.GetCrudAuditLogsAsync(filter, ct)));

        group.MapGet("/page-events", async (
            [AsParameters] PageEventQueryFilter filter,
            IAnalyticsQueryService queryService,
            CancellationToken ct) =>
            Results.Ok(await queryService.GetPageEventsAsync(filter, ct)));

        group.MapGet("/insights/content", async (
            string contentType,
            string contentId,
            string? applicationName,
            IAnalyticsQueryService queryService,
            CancellationToken ct) =>
            Results.Ok(await queryService.GetContentInsightsAsync(contentType, contentId, applicationName, ct)));

        group.MapGet("/insights/growth", async (
            string? eventType,
            string? contentType,
            string? applicationName,
            int? days,
            IAnalyticsQueryService queryService,
            CancellationToken ct) =>
            Results.Ok(await queryService.GetGrowthInsightsAsync(
                eventType, contentType, applicationName, days is null or <= 0 ? 7 : days.Value, ct)));

        group.MapGet("/insights/top-content", async (
            string? contentType,
            string? applicationName,
            int? days,
            int? topCount,
            IAnalyticsQueryService queryService,
            CancellationToken ct) =>
            Results.Ok(await queryService.GetTopContentAsync(
                contentType, applicationName, days is null or <= 0 ? 30 : days.Value, topCount is null or <= 0 ? 10 : topCount.Value, ct)));

        group.MapGet("/schema", (IAnalyticsQueryService queryService) =>
            Results.Ok(queryService.GetSchemaMetadata()));

        return endpoints;
    }
}