# Short & Simple File Guide

One-line explanation of **what every file does** across `CentralAnalytics.SDK`, `CentralAnalytics.Api`, `UserSampleApi`, and `BlogApi`.

---

## 1. `src/CentralAnalytics.SDK` (The Reusable NuGet Library)

### Configuration & Registration
| File | What It Does |
| --- | --- |
| `CentralAnalytics.SDK.csproj` | Project settings, `.NET 10` target, EF Core & NuGet package config. |
| `Configuration/CentralAnalyticsOptions.cs` | All settings (`ConnectionString`, `ApplicationName`, `SchemaName`, `BatchSize`, `CaptureILogger`, `AutoTrackRequests`, `EnableCrudAuditing`, etc.). |
| `Extensions/ServiceCollectionExtensions.cs` | `AddCentralAnalyticsLogging(...)` — registers DbContext, queues, background workers, logger provider, startup filter, and query service in one line. |
| `Extensions/ModelBuilderExtensions.cs` | `ApplyCentralAnalyticsModel("analytics")` — adds the 3 SDK tables to **any host app's `DbContext`** so the host's migrations create them. |
| `Extensions/AnalyticsAuditingExtensions.cs` | `AddCentralAnalyticsAuditing(sp)` — attaches the EF Core CRUD audit interceptor to a host app's `DbContext`. |
| `Extensions/IEndpointRouteBuilder.cs` | `MapCentralAnalyticsEndpoints()` — exposes all 7 read-only `/analytics/*` endpoints on the host app (visible in Swagger). |

### Contracts (Interfaces & DTOs)
| File | What It Does |
| --- | --- |
| `Abstractions/AnalyticsContracts.cs` | Defines `IAppLogService` (`Log`, `LogError`, `LogCrud`), `LogEntry`, `CrudAuditEntry`, and `CrudOperation`. |
| `Abstractions/PageEventEntry.cs` | Defines `IPageAnalyticsTracker` (`TrackPageEvent`) and `PageEventEntry`. |
| `Abstractions/IAnalyticsQueryService.cs` | Defines read-only query methods, filter records, `PagedResult<T>`, and Insights DTOs (`ContentInsightsDto`, `GrowthInsightsDto`, `TopContentDto`, schema metadata). |

### Database & Tables (`analytics` schema)
| File | What It Does |
| --- | --- |
| `Data/AnalyticsDbContext.cs` | EF Core context for `OperationLogs`, `CrudAuditLogs`, and `PageEvents` (calls `ApplyCentralAnalyticsModel`). |
| `Data/Entities/OperationLogEntity.cs` | Table for `ILogger` logs, manual logs, and unhandled exceptions. |
| `Data/Entities/CrudAuditLogEntity.cs` | Table for EF Core `Added` / `Modified` / `Deleted` audit records with `ChangesJson`. |
| `Entities/PageEventEntity.cs` | Table for HTTP requests, page views, likes, comments, shares, saves, and custom events. |
| `Data/AnalyticsSchemaBootstrapper.cs` | Safety check on startup that creates the `analytics` schema and `PageEvents` table if missing. |
| `Data/DesignTimeAnalyticsDbContextFactory.cs` | Lets `dotnet ef` create `AnalyticsDbContext` at design time for SDK migrations. |
| `Data/Migrations/*` | EF Core migration files that create/update the `analytics.*` tables. |

### Background Write Pipeline (Non-Blocking)
| File | What It Does |
| --- | --- |
| `Internal/BoundedLogChannel.cs` | In-memory bounded `Channel<T>` queue for operation logs and manual CRUD audits. |
| `Internal/AnalyticsBatchFlusher.cs` | Implements `IAppLogService` and flushes queued logs/audits to SQL Server in batches. |
| `Ingestion/SdkIngestionQueue.cs` | In-memory bounded `Channel<T>` queues for `PageEvents` and EF interceptor `AuditEvents`. |
| `Ingestion/PageAnalyticsTracker.cs` | Implements `IPageAnalyticsTracker`; redacts metadata and puts page events into the queue. |
| `Ingestion/SdkAnalyticsFlusher.cs` | Background worker that flushes `PageEvents` to SQL Server every few seconds (and on shutdown). |
| `Ingestion/SdkAuditFlusher.cs` | Background worker that flushes `CrudAuditLogs` from the EF interceptor to SQL Server. |

### Automatic Capture & Security
| File | What It Does |
| --- | --- |
| `Internal/CentralAnalyticsStartupFilter.cs` | Automatically runs on every HTTP request: creates/reads `X-Correlation-Id`, pushes `RequestLogContext`, times requests, detects `Post`/`Category`/`User` + `Like`/`Comment`/`Share`/`Save`, and logs unhandled exceptions. |
| `Auditing/AnalyticsAuditSaveChangesInterceptor.cs` | Automatically intercepts `SaveChanges` on the host `DbContext` to capture `Added` / `Modified` / `Deleted` changes, `ActorId`, `CorrelationId`, and redacted `ChangesJson`. |
| `Logging/AnalyticsLoggerProvider.cs` | Connects the SDK to ASP.NET Core's built-in `ILogger` (skips SDK/EF internal logs to prevent infinite loops). |
| `Logging/AnalyticsLogger.cs` | Formats, redacts, and forwards each `ILogger` message to `IAnalyticsLogSink`. |
| `Logging/IAnalyticsLogSink.cs` | Interface between `AnalyticsLogger` and the background queue. |
| `Logging/AnalyticsLogSink.cs` | Reads `CorrelationId`, `RequestPath`, `StatusCode`, and `UserId` from `RequestLogContext` and enqueues the log. |
| `Logging/RequestLogContext.cs` | `AsyncLocal<T>` storing current HTTP request's `CorrelationId`, `RequestPath`, `UserId`, and `StatusCode`. |
| `Logging/AnalyticsCorrelationContext.cs` | `AsyncLocal<string?>` storing the current `CorrelationId` across async calls. |
| `Internal/SecretRedactor.cs` | Masks sensitive values (`password`, `token`, `apikey`, `Bearer ...`, `key=value`) with `***REDACTED***` and truncates huge text. |

### Read-Only Query Layer
| File | What It Does |
| --- | --- |
| `Internal/AnalyticsQueryService.cs` | Implements all `AsNoTracking()` queries: paged logs, audits, page events, content insights, growth %, top content, and runtime EF Core schema metadata. |

---

## 2. `src/CentralAnalytics.Api` (Standalone Central Ingestion API)
| File | What It Does |
| --- | --- |
| `Program.cs` | Hosts batch log/audit ingestion (`POST /api/v1/analytics/...`), read endpoints (`GET`), and `/health`. |
| `Middleware/ApiKeyMiddleware.cs` | Blocks requests without a valid `X-Analytics-Api-Key` header (fails closed if missing). |
| `Ingestion/AnalyticsIngestionModels.cs` | Request/response DTOs for batch ingestion. |
| `Ingestion/AnalyticsApiFlusher.cs` | Background worker that redacts and flushes ingested logs/audits to SQL Server. |
| `appsettings.json` | Connection string and `AnalyticsApi:ApiKey` config. |

---

## 3. `src/UserSampleApi` (Sample Consumer API)
| File | What It Does |
| --- | --- |
| `Program.cs` | Registers `CentralAnalytics.SDK`, `AppDbContext`, Swagger, `CorrelationIdMiddleware`, and controllers. |
| `Data/AppDbContext.cs` | App DB with `Users` table + `modelBuilder.ApplyCentralAnalyticsModel("analytics")`. |
| `Models/UserEntity.cs` | `User` database entity. |
| `Services/UserService.cs` | CRUD business logic for users. |
| `Controllers/UsersController.cs` | 6 REST endpoints for `/User` CRUD. |
| `Middleware/CorrelationIdMiddleware.cs` | Reads/creates `X-Correlation-Id` and echoes it on the response. |

---

## 4. `BlogApi` (Real Consumer App — `Friday-sudo/BlogApi`, branch `Fixes`)
| File | What It Does |
| --- | --- |
| `BlogApi.csproj` | `.NET 10` project referencing `CentralAnalytics.SDK` `1.0.8-beta-g7661f61af6`, EF Core, JWT, and Swagger. |
| `Program.cs` | Wires SQL Server `BlogDbContext` + `AddCentralAnalyticsAuditing`, JWT auth, `AddCentralAnalyticsLogging`, Swagger, auto-migration + admin seeding, and `MapCentralAnalyticsEndpoints()`. |
| `Data/BlogDbContext.cs` | App tables (`Users`, `Categories`, `BlogPosts`, `Comments`) + `modelBuilder.ApplyCentralAnalyticsModel("analytics")`. |
| `Models/BlogModels.cs` & `UserEntity.cs` | Database entities and request/response DTOs. |
| `Auth/JwtSettings.cs` & `JwtTokenService.cs` | JWT settings and token generator. |
| `Controllers/AuthController.cs` | Login (`/api/auth/login`) and current user (`/api/auth/me`). |
| `Controllers/PostsController.cs` | Full blog post CRUD + publish, like, unlike, share, save, stats. |
| `Controllers/CommentsController.cs` | Comment CRUD + like per post. |
| `Controllers/CategoriesController.cs` | Category CRUD. |
| `Controllers/TagsController.cs` | List tags and get posts by tag. |
| `Controllers/UsersController.cs` | User management endpoints. |
| `Extensions/ApiInfoEndpoints.cs` | `app.MapApiInfo()` — returns API metadata and endpoint list on `GET /`. |
| `Migrations/*` | Creates all `dbo.*` + `analytics.*` tables inside `BlogApiDb`. |

---

## 5. Repo Root Docs & CI/CD
| File | What It Does |
| --- | --- |
| `.github/workflows/publish-sdk.yml` | GitHub Actions workflow that builds and packs `CentralAnalytics.SDK` into a `.nupkg` artifact automatically. |
| `Directory.Build.props` & `version.json` | Configures automatic Git-based versioning (`Nerdbank.GitVersioning`). |
| `README.md` | Short project overview and quick-start commands. |
| `INTEGRATION_GUIDE.md` | Full step-by-step guide to plug `CentralAnalytics.SDK` into any `.NET 10` app. |
| `DOTNET_INTERVIEW_QA.md` | 35 simple `.NET` interview Q&As based on this project. |
| `PIP_REVIEW_QA.md` | Focused review Q&A + live SQL/C#/CLI cheatsheet. |
| `PIP_ACTION_PLAN.md` | 16-day hands-on improvement plan, SQL practice pack, and WIP template. |
