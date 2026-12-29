# CentralAnalytics.SDK (.NET 10)

Reusable, headless, SQL Server-backed logging, CRUD auditing, and product/traffic analytics NuGet library for any .NET 10 application (blogs, e-commerce, APIs, etc.), plus a central ingestion API (`CentralAnalytics.Api`) and SQL-backed sample API (`UserSampleApi`).

## Projects
- **`src/CentralAnalytics.SDK`** — NuGet library (`analytics` schema, `__CentralAnalyticsMigrationsHistory`, non-blocking `Channel<T>` pipeline, `SecretRedactor`, `AnalyticsLoggerProvider`, rollups, retention, auto-migrations, tracking middleware, and read-only query/endpoints layer).
- **`src/CentralAnalytics.Api`** — standalone ingestion & query API with `X-Analytics-Api-Key` middleware, `X-Correlation-Id` preservation, secret redaction, and batched SQL flushing.
- **`src/UserSampleApi`** — SQL-backed sample Web API with Swagger, CRUD endpoints, and `MapCentralAnalyticsEndpoints("/analytics")`.

## Endpoints Exposed by `MapCentralAnalyticsEndpoints("/analytics")`
- `GET /analytics/logs` — filtered, paged `OperationLogs`
- `GET /analytics/audits` — filtered, paged `CrudAuditLogs`
- `GET /analytics/events` — filtered, paged `AnalyticsEvents`
- `GET /analytics/rollups` — filtered, paged `AnalyticsDailyRollups`
- `GET /analytics/summary` — KPI totals, error count, unique users/sessions, avg latency, top events & paths
- `GET /analytics/timeseries` — daily trend points (optional `?eventName=...`)
- `GET /analytics/schema` — runtime EF Core table & column metadata
- `GET /analytics/insights/growth` — period-over-period growth % (events, reach, value)
- `GET /analytics/insights/entity?entityType=Post&entityId=42` — views, reach, likes, comments, shares, saves, engagement rate %, and full breakdown
- `GET /analytics/insights/top-content` — top-performing posts/products ranked by engagement & views
- `GET /analytics/insights/active-hours` — audience activity by hour (UTC) and day of week

## Final Steps (Requires .NET 10 SDK)
```powershell
# 1. Generate migration for AnalyticsEvents & AnalyticsDailyRollups
dotnet ef migrations add AddAnalyticsEventsAndRollups --project src/CentralAnalytics.SDK --output-dir Data/Migrations

# 2. Run UserSampleApi (EnableAutoMigrations applies SDK migrations on startup)
dotnet run --project src/UserSampleApi

# 3. Pack the SDK as a local .nupkg
dotnet pack src/CentralAnalytics.SDK -c Release -o ./artifacts
```
