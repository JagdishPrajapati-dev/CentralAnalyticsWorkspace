# PIP Review & .NET Technical Q&A (Ready for Today)

Short, simple, clear answers you can **say out loud** in your review today — covering all 5 areas from your TL's email (**Fundamentals + SQL**, **Your Own Code**, **Debugging**, **Testing**, and **Ownership**).

---

## PART A — Technical Fundamentals (C#, .NET & SQL)

### 1. C# & OOP Basics

**Q: What are the 4 pillars of OOP?**
- **Encapsulation:** Hiding internal details and exposing only what's needed (e.g., `private` fields, `public` methods).
- **Abstraction:** Showing *what* something does, hiding *how* (e.g., `IAnalyticsQueryService` interface vs `AnalyticsQueryService` class).
- **Inheritance:** One class reusing another class's behavior (e.g., `AnalyticsBatchFlusher : BackgroundService`).
- **Polymorphism:** Same method name, different behavior (e.g., overriding `ExecuteAsync` in different `BackgroundService` classes).

**Q: What is the difference between `interface` and `abstract class`?**
- **`interface`:** A contract — defines *what* methods exist (no fields/state). A class can implement **many** interfaces.
- **`abstract class`:** Can have both method definitions and shared code/fields. A class can inherit from only **one** base class.

**Q: What is the difference between a `class` and a `record`?**
- **`class`:** Compared by reference (memory address). Good for mutable entities like `BlogPostEntity`.
- **`record`:** Compared by value (its data). Immutable by default. Great for DTOs like `LogQueryFilter` and `PagedResult<T>`.

**Q: What is the difference between `string` and `StringBuilder`?**
- `string` is immutable — every `+` creates a new string in memory.
- `StringBuilder` modifies text in place — better inside loops.

**Q: What is `async` / `await`?**
It lets a method wait for slow I/O (like a SQL query or HTTP call) **without blocking the thread**. That thread can serve other users while waiting.

**Q: What is `CancellationToken`?**
A signal that tells an async method to stop if the user cancels the request or the server shuts down. It saves CPU and database resources.

**Q: What is `null` handling (`?`, `??`, `?.`) in C#?**
- `string?` — variable is allowed to be `null`.
- `a ?? b` — use `b` if `a` is `null`.
- `user?.Name` — access `Name` only if `user` is not `null` (otherwise return `null`, no crash).

**Q: What is the difference between `IEnumerable<T>` and `IQueryable<T>`?**
- **`IEnumerable<T>`:** Filters data **in memory** (C#).
- **`IQueryable<T>`:** Builds a **SQL query** and filters data **in SQL Server** before returning rows (much faster for big tables — used in `AnalyticsQueryService`).

**Q: What is `var` in C#?**
The compiler figures out the type at compile time — it's still strongly typed, just shorter to write.

**Q: What is the difference between `==` and `.Equals()`?**
- For value types (`int`, `Guid`), both compare values.
- For reference types (`class`), `==` usually compares memory reference, while `.Equals()` can be overridden to compare values. (For `string` and `record`, both compare values.)

---

### 2. SQL & Database Basics (With `BlogApiDb` Examples)

**Q: What is a Primary Key (PK) vs Foreign Key (FK)?**
- **Primary Key:** Uniquely identifies every row in a table (cannot be `NULL` or duplicate), e.g., `BlogPosts.Id`.
- **Foreign Key:** Links a column in one table to a PK in another table to enforce relationships, e.g., `Comments.PostId` → `BlogPosts.Id`.
- *In `CentralAnalytics.SDK`, `analytics.*` tables have **no hard foreign keys** so they stay independent of the host app's tables.*

**Q: What is the difference between `INNER JOIN` and `LEFT JOIN`?**
- **`INNER JOIN`:** Returns only matching rows from both tables.
- **`LEFT JOIN`:** Returns **all** rows from the left table, plus matching rows from the right (or `NULL` if no match).
```sql
SELECT p.Title, c.Name AS CategoryName
FROM dbo.BlogPosts p
LEFT JOIN dbo.Categories c ON p.CategoryId = c.Id;
```

**Q: What is the difference between `WHERE` and `HAVING`?**
- **`WHERE`** filters individual rows **before** `GROUP BY`.
- **`HAVING`** filters grouped results **after** `GROUP BY`.
```sql
SELECT EventType, COUNT(*) AS Total
FROM analytics.PageEvents
WHERE ContentType = 'Post'
GROUP BY EventType
HAVING COUNT(*) >= 1;
```

**Q: What is an Index in SQL Server?**
Like a book's index — helps SQL Server find rows fast without scanning the whole table. Downside: slightly slower writes (`INSERT`/`UPDATE`/`DELETE`) because the index must also update.
- **In my project:** Composite index on `PageEvents (ContentId, EventType, Timestamp)` speeds up `/analytics/insights/content`.

**Q: What is the difference between `DELETE`, `TRUNCATE`, and `DROP`?**
- **`DELETE`:** Removes specific rows (supports `WHERE`, logged, can rollback).
- **`TRUNCATE`:** Removes **all** rows fast (no `WHERE`, resets identity).
- **`DROP`:** Deletes the entire table structure and data.

**Q: What is a Transaction (`BEGIN`, `COMMIT`, `ROLLBACK`)?**
Groups multiple SQL statements into one all-or-nothing unit:
- `COMMIT` saves all changes permanently.
- `ROLLBACK` undoes everything if an error happens.

**Q: How do you count unique users (Reach) in SQL?**
```sql
SELECT ContentId, COUNT(DISTINCT COALESCE(ActorId, SessionId)) AS Reach
FROM analytics.PageEvents
WHERE ContentType = 'Post'
GROUP BY ContentId;
```
- `COALESCE(ActorId, SessionId)` picks `ActorId` if logged in, otherwise `SessionId`.
- `COUNT(DISTINCT ...)` avoids counting the same user twice.

**Q: How do you get the latest 10 logs in SQL?**
```sql
SELECT TOP 10 Level, Category, Message, CorrelationId, Timestamp
FROM analytics.OperationLogs
ORDER BY Timestamp DESC;
```

**Q: How do you filter by the last 7 days in SQL?**
```sql
SELECT *
FROM analytics.PageEvents
WHERE Timestamp >= DATEADD(DAY, -7, SYSUTCDATETIME());
```

**Q: What is a SQL Schema (e.g., `dbo` vs `analytics`)?**
A namespace/folder inside a database that groups tables. Using `analytics.OperationLogs` keeps SDK tables separate from the host app's `dbo.BlogPosts` tables.

**Q: What is SQL Injection and how do you prevent it?**
When user input is glued directly into a SQL string so an attacker can run malicious SQL.
- **Prevention:** Always use parameterized queries / EF Core LINQ, and validate dynamic identifiers (like schema names in `AnalyticsSchemaBootstrapper`).

---

## PART B — Your Own Code Walkthrough (Be Ready to Explain Clearly)

**Q: Explain your project in 60 seconds.**
> *"I built `CentralAnalytics.SDK`, a reusable .NET 10 NuGet library that plugs into any ASP.NET Core app (like `BlogApi`). It stores logs, automatic EF Core CRUD audits, and page/content analytics inside the host app's own SQL Server database under an isolated `analytics` schema. Writes go through in-memory `Channel<T>` queues flushed in batches by `BackgroundService` workers with secret redaction, so API requests stay fast. Any app adds `ApplyCentralAnalyticsModel("analytics")` in its `DbContext`, calls `AddCentralAnalyticsLogging(...)` + `AddCentralAnalyticsAuditing(...)` in `Program.cs`, and exposes read-only `AsNoTracking()` endpoints with `MapCentralAnalyticsEndpoints()`."*

**Q: Trace what happens step-by-step when a user calls `POST /api/posts/{id}/like`.**
1. **`CentralAnalyticsStartupFilter`** runs first: reads/creates `X-Correlation-Id`, pushes `RequestLogContext`, starts a `Stopwatch`.
2. **Authentication / Authorization** validates the JWT token (if required).
3. **`PostsController.Like(id)`** loads the post from `BlogDbContext`, increments `LikesCount`, calls `SaveChangesAsync()`.
4. **`AnalyticsAuditSaveChangesInterceptor`** hooks into `SaveChangesAsync()`, captures `OldValue`/`NewValue` for `LikesCount`, gets `ActorId` & `CorrelationId`, redacts secrets, and enqueues a `CrudAuditLogEntity` into `SdkIngestionQueue.AuditEvents`.
5. Response returns **`200 OK`** immediately (does **not** wait for analytics DB inserts).
6. Back in **`CentralAnalyticsStartupFilter`**, `ResolveEventType` maps `POST .../like` → `EventType = "Like"`, `ContentType = "Post"`, `ContentId = id`, and enqueues a `PageEventEntity` into `SdkIngestionQueue.PageEvents`.
7. **Background workers** (`SdkAuditFlusher`, `SdkAnalyticsFlusher`, `AnalyticsBatchFlusher`) drain batches every 2 seconds and save them into `analytics.CrudAuditLogs`, `analytics.PageEvents`, and `analytics.OperationLogs`.

**Q: Why use `Channel<T>` instead of saving logs inside the controller?**
Saving logs straight to SQL during the request slows down the user's response and can break the request if logging fails. `Channel<T>` queues logs in memory in microseconds and flushes them in batches in the background.

**Q: Why use `IServiceScopeFactory` inside `AnalyticsBatchFlusher` / `SdkAuditFlusher`?**
Because `BackgroundService` is a **Singleton** and `AnalyticsDbContext` is **Scoped**. You cannot inject a Scoped service directly into a Singleton, so each batch creates a short-lived scope, resolves `AnalyticsDbContext`, saves, and disposes it.

**Q: What are the 3 DI lifetimes?**
- **Singleton:** One instance for the whole app (`SdkIngestionQueue`, `BoundedLogChannel`).
- **Scoped:** One instance per HTTP request (`BlogDbContext`, `IAnalyticsQueryService`).
- **Transient:** New instance every time requested (`CentralAnalyticsStartupFilter`).

**Q: How does `modelBuilder.ApplyCentralAnalyticsModel("analytics")` help host apps?**
It registers all 3 SDK entities (`OperationLogs`, `CrudAuditLogs`, `PageEvents`) directly inside the host app's `DbContext`. So when the host app runs its own `dotnet ef migrations add` and `database update`, all `dbo.*` and `analytics.*` tables are created together in the same database.

**Q: What does `AsNoTracking()` do in `AnalyticsQueryService`?**
It tells EF Core not to track returned rows in memory because they are read-only — making `/analytics/*` queries faster and lighter.

**Q: What does `GET /analytics/insights/top-content` do?**
It groups `analytics.PageEvents` by `(ContentType, ContentId)` over the last `days` (default `30`), calculates `views`, unique `reach`, `totalEngagement` (likes + comments + shares + saves), and `engagementRatePercent`, sorts by `totalEngagement` then `views`, and returns the top `topCount` (default `10`).

**Q: What does `GET /analytics/insights/content` return?**
For one specific item (`contentType` + `contentId`), it returns `views`, `reach`, `likes`, `comments`, `shares`, `saves`, `totalEngagement`, `engagementRatePercent`, `averageDurationMs`, and the full `eventBreakdown` dictionary.

**Q: What does `GET /analytics/insights/growth` do?**
It compares the **current period** (e.g., last 7 days) against the **previous period** (7–14 days ago) and returns `currentCount`, `previousCount`, `growthDelta`, `growthPercent`, `currentReach`, `previousReach`, and `reachGrowthPercent`.

**Q: What does `GET /analytics/schema` do?**
Reads table names, column names, SQL data types, nullability, max length, and primary keys directly from EF Core's compiled runtime model (`_db.Model.GetEntityTypes()`). *(Better than reading `.cs` migration files on disk because `.cs` files aren't included inside a compiled `.nupkg`.)*

**Q: How does `SecretRedactor` protect sensitive data?**
Uses compile-time `[GeneratedRegex]` to replace JSON secrets (`password`, `token`, `apikey`, `authorization`, `connectionstring`, etc.), `Bearer <token>` values, and plain-text `key=value` secrets with `***REDACTED***`, and truncates text longer than `MaxTextLength` (`8,000`).

**Q: What is `IStartupFilter` and why did you use it?**
It lets the SDK automatically plug request-tracking middleware into a host app's pipeline without requiring the host app to write `app.Use...()` in `Program.cs`. Endpoints stay in `app.MapCentralAnalyticsEndpoints()` so they appear cleanly in Swagger.

**Q: Why exclude `CentralAnalytics.SDK` and `Microsoft.EntityFrameworkCore` inside `AnalyticsLoggerProvider`?**
To prevent an **infinite recursion loop**: saving a log runs EF Core → EF Core logs a message → `AnalyticsLoggerProvider` captures it → saves another log forever.

**Q: How does `JWT` authentication work in `BlogApi`?**
1. User logs in via `POST /api/auth/login`.
2. Password is verified with `PasswordHasher<UserEntity>`.
3. Server signs a JWT containing claims (`sub` = user ID, `role` = role, expiry).
4. Client sends `Authorization: Bearer <token>` on protected requests.
5. ASP.NET Core `JwtBearer` middleware validates the token and sets `HttpContext.User`.

---

## PART C — Debugging & Problem-Solving (Real Bugs You Hit & Fixed)

**Q: When you see an error, what is your debugging process?**
1. Read the exact error code and the first line pointing to *my* code.
2. Identify which layer failed (NuGet/Build, Startup/DI, Auth, Controller, EF Core/SQL, or Network).
3. Check the console output, `analytics.OperationLogs`, and SSMS tables.
4. Change one thing at a time, rebuild, and re-test.

**Q: Give 3 real bugs you found and fixed in this project.**
1. **Double-counting in `GetContentInsightsAsync`:**
   - *Symptom:* API returned `likes: 2, comments: 2, totalEngagement: 8` when I only performed 1 like/comment/share/save.
   - *Root cause:* The breakdown dictionary used `OrdinalIgnoreCase`, so checking both `"Like"` and `"like"` counted the same row twice.
   - *Fix:* Removed duplicate casing entries from `CountOf(...)`, re-packed, and re-verified (`likes: 1, totalEngagement: 4`).
2. **Missing `CorrelationId`, `UserId`, `RequestPath`, `ContentId` (`null` values):**
   - *Symptom:* Audit and log rows had `null` metadata fields.
   - *Root cause:* `CentralAnalyticsStartupFilter` called `RefreshUser(...)` without ever calling `RequestLogContext.Push(...)`; hardcoded `ContentType: "Route"` instead of passing `contentType`/`routeId`; and `AnalyticsLogSink` hardcoded `RequestPath`, `StatusCode`, and `UserId` to `null`.
   - *Fix:* Pushed `RequestLogContext` + `AnalyticsCorrelationContext`, passed `contentType`/`routeId`, and read all fields from `RequestLogContext.Current` in `AnalyticsLogSink` and `AnalyticsAuditSaveChangesInterceptor`.
3. **Logger loop typo & `FromDate` filter bug:**
   - `AnalyticsLoggerProvider` had `"CentralAnalysis.SDK"` instead of `"CentralAnalytics.SDK"`.
   - `GetOperationLogsAsync` used `Timestamp <= FromDate` instead of `>= FromDate`.

**Q: What is `NU1605` (the `10.0.14` vs `10.0.15` error you saw in `BlogApi`)?**
NuGet package downgrade error — happens when a library pins a transitive package version (like `System.Security.Cryptography.Pkcs` `10.0.14`) that conflicts with the host app.
- **Fix:** Reference the higher patch version in the host app, or keep the SDK on the lowest compatible `10.0.0` baseline so host apps can upgrade freely.

**Q: What causes `MSB3027: file is locked by ...` during `dotnet build`?**
The app is still running and locking its `.exe`. Stop it (`Ctrl+C`) and rebuild.

**Q: Why did `sqllocaldb` not work even after installing SSMS?**
SSMS is only the **management UI**, not the SQL Server database engine. Installing SQL Server 2022 Express LocalDB (`SqlLocalDB.msi`) provides `(localdb)\MSSQLLocalDB`.

**Q: Why did `msiexec /qn` return exit code `1603`?**
Windows Installer needed Administrator rights. Running it in an elevated (Admin) PowerShell succeeded.

---

## PART D — Testing & Quality

**Q: How did you verify `BlogApi` and `CentralAnalytics.SDK` end-to-end?**
1. Started `(localdb)\MSSQLLocalDB` and let `BlogApi` apply EF migrations to create `BlogApiDb` (`dbo.*` + `analytics.*`).
2. Tested valid flows: `GET /health`, `POST /api/auth/login`, `GET /api/auth/me`, `POST /api/categories`, `POST /api/posts`, `GET`, `PATCH`, `POST .../like`, `/share`, `/save`, `/comments`, and `/stats`.
3. Waited 4 seconds for background batch flushers.
4. Verified all 7 SDK endpoints returned real non-null data: `/analytics/logs` (4 startup logs), `/analytics/audits` (9 rows with `actorId`, `correlationId`, `recordId`, UTC `timestamp`), `/analytics/page-events` (11 rows with `contentType=Post`, `contentId`, `eventType`, `durationMs`), `/insights/content`, `/insights/growth`, `/insights/top-content`, and `/analytics/schema`.

**Q: What HTTP status codes should your API return?**
- **`200 OK`** — successful `GET`, `PUT`, `PATCH`
- **`201 Created`** — successful `POST` creating a resource
- **`204 No Content`** — successful `DELETE`
- **`400 Bad Request`** — invalid input / missing required fields
- **`401 Unauthorized`** — missing or invalid JWT / API key
- **`404 Not Found`** — resource ID doesn't exist
- **`409 Conflict`** — duplicate unique value (e.g., category slug)
- **`500 Internal Server Error`** — unexpected server error

---

## PART E — Ownership & How to Answer Honestly

**Q: What if the TL asks something you don't know?**
Don't guess or bluff. Say clearly:
> *"I'm not 100% sure about that exact detail right now. I'll check it properly, test it, and share the confirmed answer with you right after this review."*

**Q: How do you handle unfinished or untested work in your WIP?**
- Only mark a task **"Completed"** after it builds, migrates, and is tested live with valid + invalid data.
- Clearly separate **"Done & Tested"** from **"Code Written (Pending Test)"** and **"Blocked (with exact reason)"**.

**Q: Why are `CorrelationId`, `UserId`, `RequestPath` `null` on some `OperationLogs` rows?**
Because startup logs (like `Microsoft.Hosting.Lifetime`) happen **before** any HTTP request exists — so there is no request path, user, or correlation ID. All request-scoped logs, audits, and page events have them populated.

---

## PART F — Practical Code & CLI Cheatsheet (If Asked to Type/Show Live)

### 1. Basic SQL CRUD (`INSERT`, `SELECT`, `UPDATE`, `DELETE`)
```sql
-- INSERT
INSERT INTO dbo.Categories (Id, Name, Slug, Description, CreatedAtUtc)
VALUES (NEWID(), 'DotNet', 'dotnet', 'DotNet articles', SYSUTCDATETIME());

-- SELECT with filter & sort
SELECT TOP 5 Title, Status, ViewsCount, LikesCount
FROM dbo.BlogPosts
WHERE Status = 'Published'
ORDER BY ViewsCount DESC;

-- UPDATE (always include WHERE!)
UPDATE dbo.BlogPosts
SET Summary = 'Updated summary'
WHERE Slug = 'my-post';

-- DELETE (always include WHERE!)
DELETE FROM dbo.Comments
WHERE Id = '00000000-0000-0000-0000-000000000000';
```

### 2. Pagination in EF Core / LINQ (`AsNoTracking` + `Skip` / `Take`)
```csharp
var query = _db.OperationLogs.AsNoTracking().AsQueryable();

if (!string.IsNullOrWhiteSpace(filter.Level))
    query = query.Where(x => x.Level == filter.Level);

var total = await query.CountAsync(ct);
var items = await query
    .OrderByDescending(x => x.Timestamp)
    .Skip((page - 1) * pageSize)
    .Take(pageSize)
    .ToListAsync(ct);
```

### 3. Producer / Consumer with `Channel<T>`
```csharp
// Create bounded channel
var channel = Channel.CreateBounded<string>(new BoundedChannelOptions(1000)
{
    FullMode = BoundedChannelFullMode.DropOldest
});

// Producer (non-blocking inside HTTP request)
channel.Writer.TryWrite("log message");

// Consumer (inside BackgroundService)
while (await channel.Reader.WaitToReadAsync(stoppingToken))
{
    while (channel.Reader.TryRead(out var item))
    {
        batch.Add(item);
    }
    await SaveBatchAsync(batch, stoppingToken);
    batch.Clear();
}
```

### 4. Scoped `DbContext` Inside a Singleton `BackgroundService`
```csharp
using var scope = _scopeFactory.CreateScope();
var db = scope.ServiceProvider.GetRequiredService<AnalyticsDbContext>();
await db.OperationLogs.AddRangeAsync(logs, ct);
await db.SaveChangesAsync(ct);
```

### 5. Plugging `CentralAnalytics.SDK` Into Any App (`DbContext` + `Program.cs`)
```csharp
// Inside YourAppDbContext.OnModelCreating
modelBuilder.ApplyCentralAnalyticsModel("analytics");

// Inside Program.cs
builder.Services.AddDbContext<YourAppDbContext>((sp, opt) =>
{
    opt.UseSqlServer(connectionString);
    opt.AddCentralAnalyticsAuditing(sp);
});

builder.Services.AddCentralAnalyticsLogging(opt =>
{
    opt.ConnectionString = connectionString;
    opt.ApplicationName = "YourApp";
    opt.SchemaName = "analytics";
});

app.MapCentralAnalyticsEndpoints();
```

### 6. Essential `dotnet` & `git` Commands
```powershell
# Build & Run
dotnet build
dotnet run --project "C:\Users\Jk\Downloads\New folder (2)\BlogApi\BlogApi.csproj" --urls "http://localhost:5299"

# EF Core Migrations
dotnet ef migrations add AddNewColumn --project "C:\path\to\App"
dotnet ef database update --project "C:\path\to\App"

# Pack NuGet library
dotnet pack src/CentralAnalytics.SDK/CentralAnalytics.SDK.csproj -c Release -o "C:\local-nuget"

# LocalDB
sqllocaldb info
sqllocaldb start MSSQLLocalDB

# Git
git status
git diff
git pull origin feature/central-analytics-sdk-part3-content-nuget
```

### 7. Quick Demo Flow (3 Minutes Live)
1. Open **Swagger** at `http://localhost:5299/swagger`.
2. Call `POST /api/auth/login` (`admin` / `ChangeMe123!`) → copy JWT → click **Authorize** → paste token.
3. Call `POST /api/posts`, `POST /api/posts/{id}/like`, `POST /api/posts/{id}/comments`.
4. Wait 3 seconds → call `GET /analytics/audits`, `GET /analytics/page-events`, `GET /analytics/insights/content?contentType=Post&contentId=<id>`.
5. Open **SSMS** (`(localdb)\MSSQLLocalDB` → `BlogApiDb`) and show the exact same rows in `analytics.CrudAuditLogs` and `analytics.PageEvents`.
