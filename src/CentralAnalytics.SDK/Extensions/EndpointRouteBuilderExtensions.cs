using CentralAnalytics.SDK.Abstractions;
using CentralAnalytics.SDK.Middleware;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CentralAnalytics.SDK.Extensions;

public static class EndpointRouteBuilderExtensions
{
    public static IApplicationBuilder UseCentralAnalyticsTracking(this IApplicationBuilder app)
        => app.UseMiddleware<CentralAnalyticsRequestMiddleware>();

    public static RouteGroupBuilder MapCentralAnalyticsEndpoints(
        this IEndpointRouteBuilder endpoints,
        string routePrefix = "/analytics")
    {
        var group = endpoints.MapGroup(routePrefix).WithTags("CentralAnalytics");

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

        group.MapGet("/events", async (
            [AsParameters] AnalyticsEventQueryFilter filter,
            IAnalyticsQueryService queryService,
            CancellationToken ct) =>
            Results.Ok(await queryService.GetAnalyticsEventsAsync(filter, ct)));

        group.MapGet("/rollups", async (
            [AsParameters] RollupQueryFilter filter,
            IAnalyticsQueryService queryService,
            CancellationToken ct) =>
            Results.Ok(await queryService.GetDailyRollupsAsync(filter, ct)));

        group.MapGet("/summary", async (
            [AsParameters] SummaryQueryFilter filter,
            IAnalyticsQueryService queryService,
            CancellationToken ct) =>
            Results.Ok(await queryService.GetDashboardSummaryAsync(filter, ct)));

        group.MapGet("/timeseries", async (
            [AsParameters] SummaryQueryFilter filter,
            string? eventName,
            IAnalyticsQueryService queryService,
            CancellationToken ct) =>
            Results.Ok(await queryService.GetTimeSeriesAsync(filter, eventName, ct)));

        group.MapGet("/schema", (IAnalyticsQueryService queryService) =>
            Results.Ok(queryService.GetSchemaMetadata()));

        // Instagram Insights-style analytics endpoints
        group.MapGet("/insights/growth", async (
            string? applicationName,
            string? eventName,
            int? days,
            IAnalyticsQueryService queryService,
            CancellationToken ct) =>
            Results.Ok(await queryService.GetGrowthInsightsAsync(
                applicationName,
                eventName,
                days is null or <= 0 ? 7 : days.Value,
                ct)));

        group.MapGet("/insights/entity", async (
            string entityType,
            string entityId,
            string? applicationName,
            IAnalyticsQueryService queryService,
            CancellationToken ct) =>
            Results.Ok(await queryService.GetEntityInsightsAsync(entityType, entityId, applicationName, ct)));

        group.MapGet("/insights/top-content", async (
            string? entityType,
            string? applicationName,
            int? days,
            int? topCount,
            IAnalyticsQueryService queryService,
            CancellationToken ct) =>
            Results.Ok(await queryService.GetTopContentInsightsAsync(
                entityType,
                applicationName,
                days is null or <= 0 ? 30 : days.Value,
                topCount is null or <= 0 ? 10 : topCount.Value,
                ct)));

        group.MapGet("/insights/active-hours", async (
            string? applicationName,
            int? days,
            IAnalyticsQueryService queryService,
            CancellationToken ct) =>
            Results.Ok(await queryService.GetAudienceActivityAsync(
                applicationName,
                days is null or <= 0 ? 30 : days.Value,
                ct)));

        return group;
    }
}
