# CentralAnalytics.SDK — Complete Integration Guide

A step-by-step guide to integrating **`CentralAnalytics.SDK`** (`.NET 10`) into any ASP.NET Core application (Blog, E-Commerce, SaaS API, etc.) with **database isolation**, **non-blocking background writes**, **automatic EF Core CRUD auditing**, **automatic HTTP/page tracking**, **`ILogger` capture**, **secret redaction**, and **Instagram Insights-style analytics endpoints**.

---

## 1. How It Works (Architecture)

```mermaid
flowchart TD
    A["Host App Request"] --> B["CentralAnalyticsStartupFilter<br/>(CorrelationId, RequestLogContext,<br/>Duration, Status, EventType)"]
    B --> C["Host Controllers / Endpoints"]
    C --> D["Host DbContext.SaveChanges()<br/>(AnalyticsAuditSaveChangesInterceptor)"]
    C --> E["Standard ILogger calls<br/>(AnalyticsLoggerProvider)"]
    C --> F["Optional manual calls:<br/>IAppLogService / IPageAnalyticsTracker"]

    B --> Q["In-Memory Bounded Channels<br/>(never blocks HTTP response)"]
    D --> Q
    E --> Q
    F --> Q

    Q --> W["Background Flushers<br/>AnalyticsBatchFlusher | SdkAuditFlusher | SdkAnalyticsFlusher<br/>(SecretRedactor + Batch SaveChanges)"]
    W --> DB[("Host SQL Server DB<br/>analytics.OperationLogs<br/>analytics.CrudAuditLogs<br/>analytics.PageEvents")]

    DB --> R["Read-Only Endpoints (AsNoTracking)<br/>app.MapCentralAnalyticsEndpoints()"]
    R --> API["/analytics/logs | /audits | /page-events<br/>/insights/content | /insights/growth<br/>/insights/top-content | /schema"]
```

- All SDK tables live inside an isolated **`analytics` schema** inside your host app's **existing SQL Server database** (no hard foreign keys to your app tables).
- Your host app's own EF Core migration creates and manages both your `dbo.*` tables and the `analytics.*` tables.

---

## 2. Prerequisites

- **.NET 10 SDK** (`dotnet --list-sdks` should show `10.0.x`)
- **SQL Server** or **SQL Server LocalDB** (`(localdb)\MSSQLLocalDB`)
- **EF Core CLI** (`dotnet tool install --global dotnet-ef`)
- Host application targeting **`net10.0`**

---

## 3. Step 1 — Pack & Install `CentralAnalytics.SDK`

### Option A: Pack locally and install from a local folder
```powershell
# 1. Pack the SDK into C:\local-nuget
dotnet pack src/CentralAnalytics.SDK/CentralAnalytics.SDK.csproj -c Release -o "C:\local-nuget"

# 2. Add the package to your host application (replace version with the generated .nupkg version)
dotnet add "C:\path\to\YourApp\YourApp.csproj" package CentralAnalytics.SDK --source "C:\local-nuget"
```

### Option B: Add a `<PackageReference>` with a local source in `YourApp.csproj`
```xml
<ItemGroup>
  <PackageReference Include="CentralAnalytics.SDK" Version="1.0.8-beta-g7661f61af6" />
</ItemGroup>
```
Restore using your local folder alongside nuget.org:
```powershell
dotnet restore "C:\path\to\YourApp\YourApp.csproj" -p:RestoreAdditionalProjectSources="C:\local-nuget"
```

### Option C: Download from GitHub Actions
The repo's `.github/workflows/publish-sdk.yml` automatically builds, packs, and uploads the `CentralAnalytics-SDK` `.nupkg` artifact on every push touching `src/CentralAnalytics.SDK/**`, `version.json`, or `Directory.Build.props`.

---

## 4. Step 2 — Add Your SQL Server Connection String

In your host app's `appsettings.json` / `appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "AppDb": "Server=(localdb)\\MSSQLLocalDB;Database=YourAppDb;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
```

---

## 5. Step 3 — Register the SDK Tables in Your Host `DbContext`

Add **one line** inside `OnModelCreating(ModelBuilder modelBuilder)`:

```csharp
using CentralAnalytics.SDK.Extensions;
using Microsoft.EntityFrameworkCore;

public sealed class YourAppDbContext : DbContext
{
    public YourAppDbContext(DbContextOptions<YourAppDbContext> options) : base(options) { }

    // Your app's own DbSets...

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure your app's own entities here...

        // One line: registers analytics.OperationLogs, analytics.CrudAuditLogs,
        // and analytics.PageEvents into your host app's EF Core model.
        modelBuilder.ApplyCentralAnalyticsModel("analytics");
    }
}
```

---

## 6. Step 4 — Wire `Program.cs`

```csharp
using CentralAnalytics.SDK.Extensions;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("AppDb")
    ?? throw new InvalidOperationException("Missing ConnectionStrings:AppDb.");

// 1. Register your host DbContext WITH automatic CRUD auditing interceptor
builder.Services.AddDbContext<YourAppDbContext>((serviceProvider, options) =>
{
    options.UseSqlServer(connectionString);
    options.AddCentralAnalyticsAuditing(serviceProvider);
});

// 2. Register CentralAnalytics.SDK logging, auditing, page tracking, and query services
builder.Services.AddCentralAnalyticsLogging(opt =>
{
    opt.ConnectionString = connectionString;
    opt.ApplicationName = "YourApp";
    opt.Environment = builder.Environment.EnvironmentName;
    opt.SchemaName = "analytics";
});

builder.Services.AddControllers();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

// 3. Expose all read-only /analytics/* endpoints on the host endpoint graph (visible in Swagger)
app.MapCentralAnalyticsEndpoints();

app.MapControllers();
app.Run();
```

> **Note:** Calling `app.MapCentralAnalyticsEndpoints()` is required so routes appear on your host app's endpoint graph (including Swagger/OpenAPI). Request tracking itself is wired automatically via `IStartupFilter`.

---

## 7. Step 5 — Run EF Core Migrations

Because `modelBuilder.ApplyCentralAnalyticsModel("analytics")` is inside your host `DbContext`, your **normal app migration** creates everything in one shot:

```powershell
dotnet ef migrations add InitialWithAnalytics --project "C:\path\to\YourApp"
dotnet ef database update --project "C:\path\to\YourApp"
```

Tables created inside your database:
- **`analytics.OperationLogs`** — `ILogger` logs, manual logs, unhandled exceptions
- **`analytics.CrudAuditLogs`** — automatic EF Core `Added` / `Modified` / `Deleted` audits (with `OldValue`/`NewValue` diffs for updates)
- **`analytics.PageEvents`** — automatic HTTP/page tracking + custom engagement events

*(If you upgrade the SDK later and columns change, just run `dotnet ef migrations add SyncCentralAnalyticsModel` and `dotnet ef database update` in your host app.)*

---

## 8. Configuration Options (`CentralAnalyticsOptions`)

| Property | Default | Description |
| --- | --- | --- |
| `ConnectionString` | `""` | **Required.** SQL Server connection string for the database holding the `analytics` schema. |
| `ApplicationName` | `"SampleApi"` | Tags every log, audit, and page event so multiple apps can share one DB safely. |
| `Environment` | `"Development"` | Environment name (`Development`, `Staging`, `Production`). |
| `SchemaName` | `"analytics"` | SQL Server schema name for SDK tables. Must match what you pass to `ApplyCentralAnalyticsModel(...)`. |
| `ChannelCapacity` | `10_000` | Maximum items buffered in memory per queue. |
| `BatchSize` | `100` | Maximum items flushed per database batch. |
| `FlushIntervalSeconds` | `2` | Interval for background flushers to persist queued records. |
| `MaxTextLength` | `8_000` | Max character length before `SecretRedactor` truncates with `...[TRUNCATED]`. |
| `EnableAutoMigrations` | `false` | Optional flag for standalone `AnalyticsDbContext` migrations. |
| `CaptureILogger` | `true` | Automatically captures standard `ILogger` calls (`Information`+), skipping SDK/EF internals. |
| `AutoTrackRequests` | `true` | Automatically tracks HTTP requests, duration, correlation ID, and unhandled exceptions. |
| `AutoMapEndpoints` | `true` | Controls whether `app.MapCentralAnalyticsEndpoints()` registers the `/analytics/*` endpoints. |
| `EndpointsRoutePrefix` | `"/analytics"` | Base route prefix for the read-only analytics endpoints. |
| `EnableCrudAuditing` | `true` | Enables/disables `AnalyticsAuditSaveChangesInterceptor`. |
| `ExcludedAuditProperties` | `Password`, `PasswordHash`, `SecurityStamp`, etc. | Entity property names excluded from `CrudAuditLogs.ChangesJson`. |

---

## 9. Automatic Tracking Behavior

When `AutoTrackRequests = true`, `CentralAnalyticsStartupFilter` automatically:
1. Reads or generates `X-Correlation-Id` and echoes it on the response header.
2. Pushes `RequestLogContext` + `AnalyticsCorrelationContext` so **logs, CRUD audits, and page events share the same `CorrelationId` and `UserId`**.
3. Skips `/analytics`, `/health`, `/swagger`, and `/favicon.ico` to prevent feedback loops.
4. Infers `ContentType` & `ContentId` from routes:
   - `/api/posts/{id}` → `ContentType = "Post"`, `ContentId = id`
   - `/api/categories/{id}` → `ContentType = "Category"`, `ContentId = id`
   - `/api/users/{id}` → `ContentType = "User"`, `ContentId = id`
5. Infers `EventType` automatically:
   - `POST .../like` → `Like` | `DELETE .../like` → `Unlike`
   - `POST .../share` → `Share`
   - `POST .../save` → `Save`
   - `POST .../comments` → `Comment`
   - Other `GET` → `PageView` | Other methods → `ApiRequest`
6. Logs any unhandled exception to `analytics.OperationLogs` (`Category = "UnhandledException"`) before rethrowing.

---

## 10. Optional Manual Tracking

Use these when you want custom domain events (e.g., e-commerce orders, custom blog actions, or business logs):

```csharp
// Custom operational log / error / manual CRUD audit
public class OrdersController(IAppLogService log, IPageAnalyticsTracker tracker) : ControllerBase
{
    [HttpPost]
    public IActionResult Checkout(Guid orderId)
    {
        log.Log("Information", "Orders.Checkout", $"Order {orderId} placed");

        tracker.TrackPageEvent(new PageEventEntry(
            EventType: "OrderCompleted",
            ContentType: "Order",
            Path: $"/api/orders/{orderId}",
            ContentId: orderId.ToString(),
            SessionId: Request.Headers["X-Session-Id"].FirstOrDefault(),
            MetadataJson: """{"amount":999,"currency":"INR"}"""));

        return Ok();
    }
}
```

---

## 11. Built-In Read-Only Endpoints

All endpoints are mapped by `app.MapCentralAnalyticsEndpoints()` (default prefix `/analytics`) and use `AsNoTracking()`:

| Endpoint | Query Parameters | What It Returns |
| --- | --- | --- |
| `GET /analytics/logs` | `applicationName`, `level`, `correlationId`, `search`, `fromDate`, `toDate`, `page`, `pageSize` | Paged `OperationLogs` |
| `GET /analytics/audits` | `applicationName`, `entityName`, `operation`, `recordId`, `actorId`, `correlationId`, `fromDate`, `toDate`, `page`, `pageSize` | Paged `CrudAuditLogs` |
| `GET /analytics/page-events` | `applicationName`, `eventType`, `contentType`, `contentId`, `actorId`, `sessionId`, `correlationId`, `fromDate`, `toDate`, `page`, `pageSize` | Paged `PageEvents` |
| `GET /analytics/insights/content` | **`contentType`**, **`contentId`**, `applicationName` | Views, reach, likes, comments, shares, saves, `totalEngagement`, `engagementRatePercent`, `averageDurationMs`, `eventBreakdown` |
| `GET /analytics/insights/growth` | `eventType`, `contentType`, `applicationName`, `days` (default `7`) | Current vs previous period count, reach, deltas, and growth % |
| `GET /analytics/insights/top-content` | `contentType`, `applicationName`, `days` (default `30`), `topCount` (default `10`) | Top-performing items ranked by `totalEngagement` then `views` |
| `GET /analytics/schema` | *(none)* | Runtime EF Core table & column metadata (schema, table, column name, SQL type, nullability, max length, PK) |

---

## 12. Security Notes

- **`SecretRedactor`** automatically redacts JSON secret keys (`password`, `passwd`, `pwd`, `secret`, `token`, `apikey`, `api_key`, `authorization`, `connectionstring`, `client_secret`), `Bearer <token>` values, and plain-text `key=value` secrets, and caps oversized payloads at `MaxTextLength`.
- **`AnalyticsAuditSaveChangesInterceptor`** skips properties listed in `ExcludedAuditProperties` and runs `SecretRedactor.RedactAndCap(...)` on `ChangesJson`.
- **Production tip:** Protect `/analytics/*` endpoints with authentication/authorization before deploying publicly (e.g., pass `.RequireAuthorization("AdminOnly")` or wrap with your auth middleware).

---

## 13. Troubleshooting

| Issue | Fix |
| --- | --- |
| `sqllocaldb` not recognized | Install **SQL Server 2022 Express LocalDB** (SSMS alone is only the UI client and does not include the database engine). |
| `dotnet ef` fails with stale `C:\Users\...\obj\...` path | Delete `obj/` and `bin/` in your app folder, then run `dotnet restore` and `dotnet build`. |
| `CorrelationId` or `UserId` is `null` on startup logs | Expected for logs emitted before any HTTP request (e.g., `Microsoft.Hosting.Lifetime`). Request-scoped logs, audits, and events populate both automatically. |
| `Invalid column name 'Timestamp'` | Ensure your app ran the latest migration renaming `TimestampUtc` → `Timestamp`. |
| New SDK endpoints missing | Check `<PackageReference Include="CentralAnalytics.SDK" Version="..." />` points to the latest `.nupkg` (`1.0.8-beta-g7661f61af6` or newer) and `app.MapCentralAnalyticsEndpoints();` is in `Program.cs`. |
| Data not appearing immediately | Background flushers run every `FlushIntervalSeconds` (default `2s`). Wait ~2–3 seconds after calling your API before querying `/analytics/*`. |
| `NU1605` / version mismatch (e.g. SDK uses `10.0.14`, host app uses `10.0.15`) | NuGet package downgrade/mismatch caused by pinned transitive packages (such as `System.Security.Cryptography.Pkcs` `10.0.14` in `CentralAnalytics.SDK.csproj`). Fix by pinning the **higher** version directly in the host app's `.csproj` (e.g. `10.0.15` or higher), or keeping the SDK's dependencies on the lowest compatible `10.0.0` baseline so host apps can freely upgrade patch versions. |

---

## 14. Quick Verification Checklist (PowerShell)

```powershell
# 1. Start LocalDB
sqllocaldb start MSSQLLocalDB

# 2. Run your host app
dotnet run --project "C:\path\to\YourApp\YourApp.csproj" --urls "http://localhost:5299"

# 3. Call your app endpoints, wait 3s, then inspect analytics:
Start-Sleep -Seconds 3
Invoke-RestMethod "http://localhost:5299/analytics/schema"
Invoke-RestMethod "http://localhost:5299/analytics/audits?pageSize=5"
Invoke-RestMethod "http://localhost:5299/analytics/page-events?pageSize=5"
Invoke-RestMethod "http://localhost:5299/analytics/insights/growth?days=7"
Invoke-RestMethod "http://localhost:5299/analytics/insights/top-content?days=30&topCount=10"
```
