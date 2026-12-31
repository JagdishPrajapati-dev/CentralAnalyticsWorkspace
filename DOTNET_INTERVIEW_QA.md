# .NET Interview Questions & Answers (Based on CentralAnalytics.SDK)

Simple, clear, easy-to-remember answers tied directly to your real project so you can explain concepts with confidence in your interview.

---

## 1. C# & Core .NET

### Q1. What is a `record` in C# and why did you use it?
A `record` is a reference type designed for storing data (like DTOs). It automatically gives you value-based equality, clean `ToString()`, and immutability.
- **In my project:** I used `record` for filter DTOs like `LogQueryFilter`, `PageEventEntry`, and `PagedResult<T>`.

### Q2. What is `[GeneratedRegex]` and why is it better than `new Regex(...)`?
`[GeneratedRegex]` generates the regex code at **compile time** instead of parsing it at runtime. It's faster, uses less memory, and catches invalid regex patterns earlier.
- **In my project:** Used in `SecretRedactor` to redact passwords, tokens, and API keys before saving logs.

### Q3. Why should we pass `CancellationToken` to async methods?
It lets ASP.NET Core or a background service cancel ongoing work (like a DB query) when a user closes the request or the app shuts down. This saves CPU and database connections.

### Q4. What is `AsyncLocal<T>` and when do you use it?
`AsyncLocal<T>` stores data that flows automatically across `async`/`await` calls within the same logical execution (like a single HTTP request), without mixing data between different users' requests.
- **In my project:** Used in `RequestLogContext` to pass `CorrelationId`, `RequestPath`, and `UserId` to loggers and EF Core interceptors.

### Q5. What is the difference between `Dictionary` and `ConcurrentDictionary`?
`Dictionary` is **not** thread-safe — two threads writing at the same time can crash or corrupt it. `ConcurrentDictionary` is thread-safe and safe for parallel requests.
- **In my project:** Used for caching loggers in `AnalyticsLoggerProvider` and tracking pending changes in `AnalyticsAuditSaveChangesInterceptor`.

---

## 2. Concurrency & Background Processing

### Q6. What is `Channel<T>` and why did you use it instead of writing straight to SQL Server?
`Channel<T>` is a fast, thread-safe in-memory queue for producer/consumer patterns.
- **Why not write directly to SQL?** Writing logs directly inside a controller slows down the user's API response and can fail the request if the DB is busy.
- **In my project:** Requests push logs/audits/events into a bounded `Channel<T>` and return immediately; background workers save them in batches.

### Q7. What is a **bounded** channel and what happens when it's full?
A bounded channel has a fixed max capacity (e.g. `10,000` items) so memory doesn't grow forever. When full, you choose a `FullMode` like:
- `DropOldest` — drops the oldest item to make room
- `DropWrite` — drops the new item being written
- `Wait` — pauses the writer until space opens

### Q8. What is the difference between `BackgroundService` and `IHostedService`?
- `IHostedService` is the base interface with `StartAsync` and `StopAsync` (great for one-time startup work like `AnalyticsSchemaBootstrapper`).
- `BackgroundService` implements `IHostedService` and gives you an `ExecuteAsync(CancellationToken)` loop for continuous background jobs (like `AnalyticsBatchFlusher` and `SdkAuditFlusher`).

### Q9. Why use `PeriodicTimer` instead of `Task.Delay` or `System.Timers.Timer`?
`PeriodicTimer` is modern, async-friendly, doesn't overlap executions, and handles `CancellationToken` cleanly inside `while (await timer.WaitForNextTickAsync(ct))`.

### Q10. Why do we need `IServiceScopeFactory` inside a `BackgroundService`?
A `BackgroundService` is a **Singleton**, while `DbContext` is **Scoped**. You cannot inject a Scoped service directly into a Singleton (captive dependency error). Instead, inject `IServiceScopeFactory`, create a scope per batch, get `DbContext`, save, and dispose it.

---

## 3. Dependency Injection & Configuration

### Q11. What are the 3 DI lifetimes in ASP.NET Core?
- **Transient:** New instance every time it's requested (lightweight, stateless helpers).
- **Scoped:** One instance per HTTP request (like `DbContext`, repositories, query services).
- **Singleton:** One instance for the entire app lifetime (like in-memory queues, `Channel<T>`, caches).

### Q12. What is the Options Pattern (`IOptions<T>`)?
It binds a strongly-typed C# class (like `CentralAnalyticsOptions`) to settings from `appsettings.json` or a lambda delegate (`opt => { ... }`), making config easy to validate and inject anywhere.

### Q13. Why create extension methods like `AddCentralAnalyticsLogging(...)`?
It hides complex DI setup behind one clean line so any consuming app can integrate the library easily without knowing all internal classes.

---

## 4. ASP.NET Core Web & API Design

### Q14. What is Middleware in ASP.NET Core?
Middleware is a piece of code in the HTTP request/response pipeline that runs before and/or after the next middleware. Examples: authentication, logging, exception handling, correlation IDs.
- **In my project:** `CorrelationIdMiddleware` and `ApiKeyMiddleware`.

### Q15. What is `IStartupFilter`?
`IStartupFilter` lets a **library/NuGet package** automatically insert middleware into a host app's pipeline without requiring the host app to call `app.Use...()` manually.
- **In my project:** `CentralAnalyticsStartupFilter` auto-tracks HTTP requests, sets `RequestLogContext`, and logs unhandled exceptions.

### Q16. What is the difference between Controllers and Minimal APIs?
- **Controllers:** Class-based, great for large APIs with many routes, attributes, and filters (`PostsController`, `CommentsController`).
- **Minimal APIs:** Lightweight lambda routes (`app.MapGet(...)`), less boilerplate, great for small services or SDK-exposed endpoints (`MapCentralAnalyticsEndpoints()`).

### Q17. What is the difference between `PUT` and `PATCH`?
- **`PUT`** replaces the **entire** resource.
- **`PATCH`** updates only the **specific fields** you send (partial update).

### Q18. What is `IHttpContextAccessor` and when should you be careful?
It gives services (like an EF Core interceptor) access to the current `HttpContext` (user claims, headers, path). Be careful: `HttpContext` is **`null`** outside an HTTP request (like during startup or inside background threads), so always null-check it.

---

## 5. Logging & Observability

### Q19. How does a custom `ILoggerProvider` work?
ASP.NET Core calls `CreateLogger(categoryName)` for each class using `ILogger<T>`. Your provider returns a custom `ILogger` that writes logs wherever you want (file, SQL Server, Elasticsearch).
- **Important gotcha I solved:** Always exclude your own SDK and `Microsoft.EntityFrameworkCore` log categories inside the filter — otherwise logging triggers a DB write, which logs again, causing an **infinite loop**.

### Q20. What is a Correlation ID and why is it important?
It's a unique ID (`X-Correlation-Id`) attached to one HTTP request and passed into every log, audit record, and event created during that request. It lets you trace everything that happened for a single user action in one query.

---

## 6. Entity Framework Core & SQL Server

### Q21. Why use an isolated SQL schema (`analytics`) and custom migrations history table?
When a library shares the host app's database:
- Keeping tables under an `analytics` schema avoids table-name collisions with `dbo.*`.
- Having no hard foreign keys keeps the library decoupled from the host app's tables.
- A custom migrations history table (`__CentralAnalyticsMigrationsHistory`) prevents migration conflicts when running standalone SDK migrations.

### Q22. How does your SDK let any host app create the tables with its own migration?
I created a `ModelBuilder` extension method:
```csharp
modelBuilder.ApplyCentralAnalyticsModel("analytics");
```
When any host app calls that inside its `DbContext.OnModelCreating`, its own `dotnet ef migrations add` and `dotnet ef database update` automatically create `OperationLogs`, `CrudAuditLogs`, and `PageEvents`.

### Q23. What is an EF Core `SaveChangesInterceptor`?
It hooks right into `SaveChanges` / `SaveChangesAsync`. You can inspect `ChangeTracker.Entries()` to see every `Added`, `Modified`, and `Deleted` entity, capture `OldValue` / `NewValue`, and save audit logs automatically without touching controllers.

### Q24. What does `AsNoTracking()` do and why use it for read APIs?
By default, EF Core tracks every entity it loads in memory so it can detect changes later. For **read-only** APIs (like `/analytics/logs`), `AsNoTracking()` skips that overhead, making queries faster and using less memory.

### Q25. What is the difference between `DateTime.Now`, `DateTime.UtcNow`, and `DateTimeOffset`?
- **`DateTime.Now`:** Server's local time — risky when servers/users are in different time zones.
- **`DateTime.UtcNow`:** Always UTC — standard for logs and backend APIs.
- **`DateTimeOffset`:** Stores both the timestamp **and** its timezone offset (e.g. `+00:00` or `+05:30`), best for unambiguous timestamps.

### Q26. How do you get table and column names from EF Core at runtime?
Read them from the compiled EF Core model (`dbContext.Model.GetEntityTypes()`), NOT by reading `.cs` migration files on disk (because `.cs` files don't exist in a compiled `.nupkg`).
- **In my project:** `GET /analytics/schema` returns table names, column names, SQL types, nullability, max lengths, and primary keys dynamically.

---

## 7. Security & Authentication

### Q27. How does JWT Authentication work?
1. User sends username/password to `/api/auth/login`.
2. Server verifies the password hash (`PasswordHasher<T>`), signs a JWT containing claims (`sub`, `role`, expiry), and returns it.
3. Client sends `Authorization: Bearer <token>` on protected requests.
4. ASP.NET Core `JwtBearer` middleware validates the signature, issuer, audience, and expiry.

### Q28. What is the difference between Authentication and Authorization?
- **Authentication:** *Who are you?* (validating JWT or API key).
- **Authorization:** *Are you allowed to do this?* (checking roles/policies like `Admin`).

### Q29. Why should logs be redacted before persisting?
Logs and exception messages can accidentally contain passwords, JWTs, API keys, or connection strings. Redacting them (`SecretRedactor`) and truncating huge payloads protects sensitive data and prevents DB bloat.

---

## 8. NuGet Packaging, Versioning & CI/CD

### Q30. What is Semantic Versioning (SemVer)?
`MAJOR.MINOR.PATCH`:
- **PATCH** (`1.0.0` → `1.0.1`): bug fixes, no breaking changes
- **MINOR** (`1.0.1` → `1.1.0`): new backwards-compatible features
- **MAJOR** (`1.1.0` → `2.0.0`): breaking changes

### Q31. What is `NU1605` (package downgrade error) and how do you fix it?
It happens when a library pins a higher/different version of a package (like `System.Security.Cryptography.Pkcs` `10.0.14`) than the app expects.
- **Best practice for library authors:** Keep library dependencies on the lowest compatible baseline (e.g. `10.0.0`) so host apps can freely upgrade patch versions without conflicts.

### Q32. What is `Nerdbank.GitVersioning` (`nbgv`)?
It automatically calculates your NuGet package version from Git history and `version.json` (e.g., `1.0.8-beta-g7661f61af6`), so every build gets a unique, traceable version without manually editing `.csproj`.

### Q33. What does your GitHub Actions workflow do?
On every push to `src/CentralAnalytics.SDK/**`, it installs `.NET 10` and `nbgv`, restores, builds in `Release`, runs `dotnet pack` to create the `.nupkg`, and uploads it as a downloadable artifact.

---

## 9. Strong Project Questions You Might Be Asked

### Q34. "Tell me about a project you built." (60-second answer)
> *"I built `CentralAnalytics.SDK`, a reusable .NET 10 NuGet library that plugs into any ASP.NET Core app to provide logging, automatic EF Core CRUD auditing, and Instagram-style page/content analytics inside the host app's own SQL Server database under an isolated `analytics` schema. Writes go through bounded `Channel<T>` queues flushed in batches by `BackgroundService` workers with automatic secret redaction, so API requests are never blocked. Any host app just adds one line in `DbContext` (`ApplyCentralAnalyticsModel`), registers the SDK in `Program.cs`, and exposes read-only `AsNoTracking()` endpoints via `MapCentralAnalyticsEndpoints()` — including per-post engagement, growth %, top content, and runtime schema metadata."*

### Q35. "What's a tricky bug you found and fixed?"
Pick any of these real ones you fixed:
1. **Double-counting engagement bug:** In `GetContentInsightsAsync`, our breakdown dictionary used `OrdinalIgnoreCase`, so looking up both `"Like"` and `"like"` returned the same count twice (`2` instead of `1`). Caught it during live end-to-end testing against LocalDB and fixed it.
2. **Missing `CorrelationId` / `UserId` / `RequestPath`:** `CentralAnalyticsStartupFilter` called `RequestLogContext.RefreshUser(...)` without calling `RequestLogContext.Push(...)`, and `AnalyticsLogSink` hardcoded those fields to `null`. Fixing both connected logs, audits, and page events under one correlation ID.
3. **Logger infinite loop:** `AnalyticsLoggerProvider` had a typo (`CentralAnalysis.SDK` instead of `CentralAnalytics.SDK`), which would let SDK warning logs feed back into the DB writer.
4. **Inverted date filter:** `GetOperationLogsAsync` used `TimestampUtc <= FromDate` instead of `>=`.
