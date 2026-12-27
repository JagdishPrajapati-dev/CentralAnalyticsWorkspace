# CentralAnalytics.SDK (.NET 10)

Reusable, headless, SQL Server-backed logging, CRUD auditing, and product/traffic analytics NuGet library for any .NET 10 application (blogs, e-commerce, APIs, etc.).

## Features

- **Database Isolation:** Stores all tables under a configurable `analytics` schema with no hard foreign keys and a dedicated `__CentralAnalyticsMigrationsHistory` table so it safely shares the host app's existing SQL Server database.
  - `OperationLogs` — manual & `ILogger` logs, unhandled exceptions
  - `CrudAuditLogs` — entity CRUD audits (`Create`, `Read`, `Update`, `Delete`)
  - `AnalyticsEvents` — generic events (`page_view`, `product_view`, `add_to_cart`, `http_request`, etc.) with `NumericValue`/`Currency` and `PropertiesJson`
  - `AnalyticsDailyRollups` — pre-aggregated daily metrics (`EventCount`, `UniqueUsers`, `UniqueSessions`, `TotalNumericValue`, `AvgDurationMs`)
- **Non-Blocking Write Pipeline:** `IAppLogService` enqueues entries into a bounded `Channel<object>` (`DropOldest`), flushed in batches by `AnalyticsBatchFlusher`.
- **Automatic Capture (configurable):**
  - `EnableAutoMigrations` — applies EF Core migrations at startup.
  - `CaptureILogger` — captures standard `ILogger` logs (`Information`+) via `CentralAnalyticsLoggerProvider` while excluding SDK/EF internals.
  - `UseCentralAnalyticsTracking()` — captures HTTP request events, durations, status codes, correlation IDs, and unhandled exceptions.
- **Background Maintenance:**
  - `AnalyticsRollupHostedService` — computes daily rollups periodically.
  - `AnalyticsRetentionHostedService` — purges expired raw logs/audits/events based on `LogRetentionDays` / `EventRetentionDays`.
- **Security:** `SecretRedactor` redacts JSON secret keys, `Bearer` tokens, and plain-text `password=`/`secret=`/`token=`/`api_key=` pairs and truncates oversized payloads before persisting.
- **Headless Read Layer & Endpoints:**
  - `IAnalyticsQueryService` (`AsNoTracking()`) exposes filtered/paged queries, dashboard summaries, time series, and runtime EF Core schema metadata (`GetSchemaMetadata()`).
  - `app.MapCentralAnalyticsEndpoints("/analytics")` maps:
    - `GET /analytics/logs`
    - `GET /analytics/audits`
    - `GET /analytics/events`
    - `GET /analytics/rollups`
    - `GET /analytics/summary`
    - `GET /analytics/timeseries`
    - `GET /analytics/schema`

## Quick Start

```csharp
builder.Services.AddCentralAnalyticsLogging(opt =>
{
    opt.ConnectionString = builder.Configuration.GetConnectionString("AnalyticsDb")!;
    opt.ApplicationName = "MyApp";
    opt.Environment = builder.Environment.EnvironmentName;
    opt.SchemaName = "analytics";
    opt.EnableAutoMigrations = true;
    opt.CaptureILogger = true;
    opt.CaptureHttpRequests = true;
});

var app = builder.Build();
app.UseCentralAnalyticsTracking();
app.MapCentralAnalyticsEndpoints("/analytics");
```

## Remaining Commands (Requires .NET 10 SDK)

1. Generate the new EF Core migration for `AnalyticsEvents` and `AnalyticsDailyRollups`:
   ```bash
   dotnet ef migrations add AddAnalyticsEventsAndRollups --project src/CentralAnalytics.SDK --output-dir Data/Migrations
   ```
2. Build & run the sample API:
   ```bash
   dotnet run --project src/UserSampleApi
   ```
3. Pack the local `.nupkg`:
   ```bash
   dotnet pack src/CentralAnalytics.SDK -c Release -o ./artifacts
   ```
