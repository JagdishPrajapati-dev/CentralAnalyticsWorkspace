# Performance Improvement Plan (PIP) — Complete Action Plan
**Period:** 31 December 2026 – 15 January 2027 (16 Days)  
**Project Used for Practice & Demo:** `CentralAnalytics.SDK` + `BlogApi` (`BlogApiDb` on `(localdb)\MSSQLLocalDB`)

This document maps directly to every area in your TL's email so you can **practice hands-on, prove your understanding, test thoroughly, and pass the 15 January 2027 evaluation confidently.**

---

## 1. The 5 Core Focus Areas (Mapped to Your TL's Feedback)

| Area | What Your TL Wants to See | How You Will Prove It |
| --- | --- | --- |
| **A. Technical Fundamentals** | Basic programming, C#, OOP, SQL queries, DB operations | Write & run real SQL queries in SSMS on `BlogApiDb`; answer core C#/.NET questions clearly without guessing |
| **B. Code Understanding** | Know *why* your code exists and trace its flow line-by-line | Walk through `Program.cs` → `StartupFilter` → `Controller` → `Interceptor` → `Channel` → `Flusher` → SQL Server without reading notes |
| **C. Debugging & Problem-Solving** | Read error messages, check logs, find root cause independently | Use the 5-step debugging framework below and practice explaining real bugs you actually hit |
| **D. Testing & Quality** | Test with valid & invalid data *before* saying "Done" | Run the API test checklist + SQL verification queries and save screenshots/results before every WIP |
| **E. Accountability & Ownership** | Honest status, clear WIP, full ownership of submitted code | Use the strict WIP template below (never claim something is "done" unless built, migrated, and tested live) |

---

## 2. 16-Day Action Schedule (31 Dec 2026 – 15 Jan 2027)

> **Rule:** Every day, spend **30% reading** and **70% doing** (writing code, running SQL in SSMS, hitting Swagger/Postman, explaining out loud in simple words).

| Day / Date | Focus Area | Hands-On Task | Done? |
| --- | --- | --- | :---: |
| **Day 1** (31 Dec) | Setup & SQL Basics | Connect SSMS to `(localdb)\MSSQLLocalDB` → open `BlogApiDb` → run SQL Queries #1–#4 below | [ ] |
| **Day 2** (1 Jan) | SQL Joins & Aggregates | Run SQL Queries #5–#8 (`JOIN`, `GROUP BY`, `COUNT`, `DISTINCT`, `ORDER BY`) on `BlogApiDb` | [ ] |
| **Day 3** (2 Jan) | SQL Keys, Indexes & Dates | Run SQL Queries #9–#12 (PK/FK, schema separation, `WHERE Timestamp >= ...`, `UPDATE`/`DELETE` in a transaction + `ROLLBACK`) | [ ] |
| **Day 4** (3 Jan) | C# & OOP Basics | Explain out loud (with 1 code example each): class vs record, interface, async/await, `try/catch`, nullability, `CancellationToken` | [ ] |
| **Day 5** (4 Jan) | ASP.NET Core Flow | Trace 1 `POST /api/posts` request from browser/Swagger through middleware, controller, auth, and response | [ ] |
| **Day 6** (5 Jan) | DI & Options Pattern | Explain `Singleton`, `Scoped`, `Transient`, `IServiceScopeFactory`, and `IOptions<CentralAnalyticsOptions>` from your `Program.cs` | [ ] |
| **Day 7** (6 Jan) | EF Core & Migrations | Explain `BlogDbContext`, `ApplyCentralAnalyticsModel`, `OnModelCreating`, `migrations add`, `database update`, and `AsNoTracking()` | [ ] |
| **Day 8** (7 Jan) | Auditing & Channels | Trace `AnalyticsAuditSaveChangesInterceptor` → `SdkIngestionQueue` (`Channel<T>`) → `SdkAuditFlusher` → `analytics.CrudAuditLogs` | [ ] |
| **Day 9** (8 Jan) | Logging & Security | Trace `AnalyticsLoggerProvider` → `AnalyticsLogSink` → `AnalyticsBatchFlusher` → `SecretRedactor` (test sending `"password": "abc"` and confirm `***REDACTED***` in SQL) | [ ] |
| **Day 10** (9 Jan) | Analytics Math | Explain `/analytics/insights/content`, `/growth`, `/top-content`, and `/schema` and manually verify the API output against SQL queries | [ ] |
| **Day 11** (10 Jan) | Debugging Drill | Practice reading & explaining the 7 real errors in Section 4 below without looking at the answers | [ ] |
| **Day 12** (11 Jan) | Full Testing Drill | Execute the entire Testing Matrix in Section 5 (both valid & invalid inputs, 401/404/400/200/201/204) | [ ] |
| **Day 13** (12 Jan) | Small Solo Build | Add one tiny feature yourself (no copy-paste): e.g., filter `GET /api/posts?authorName=...` → test in Swagger → verify in SQL | [ ] |
| **Day 14** (13 Jan) | Mock Technical Review | Record yourself (or ask a friend) answering `DOTNET_INTERVIEW_QA.md` out loud — note weak answers and re-practice | [ ] |
| **Day 15** (14 Jan) | Demo Rehearsal | Do a clean 5-minute end-to-end demo: start app → login → CRUD → SSMS tables → `/analytics/*` endpoints | [ ] |
| **Day 16** (15 Jan) | **Final PIP Evaluation** | Present clearly, honestly, and calmly. Show working code, SQL verification, and lessons learned | [ ] |

---

## 3. SQL Practice Pack (Run in SSMS on `BlogApiDb`)

Open **SSMS → New Query** on `BlogApiDb` and run each query yourself. Make sure you can explain *what every keyword does*.

```sql
-- 1. List all tables and their schemas
SELECT TABLE_SCHEMA, TABLE_NAME
FROM INFORMATION_SCHEMA.TABLES
ORDER BY TABLE_SCHEMA, TABLE_NAME;

-- 2. Inspect latest OperationLogs
SELECT TOP 10 Level, Category, Source, CorrelationId, RequestPath, StatusCode, UserId, Timestamp
FROM analytics.OperationLogs
ORDER BY Timestamp DESC;

-- 3. Inspect latest CRUD Audits (who changed what)
SELECT TOP 10 EntityName, Operation, RecordId, ActorId, CorrelationId, ChangesJson, Timestamp
FROM analytics.CrudAuditLogs
ORDER BY Timestamp DESC;

-- 4. Inspect latest PageEvents (views, likes, comments, shares, saves)
SELECT TOP 15 EventType, ContentType, ContentId, Path, ActorId, SessionId, DurationMs, Timestamp
FROM analytics.PageEvents
ORDER BY Timestamp DESC;

-- 5. Count events grouped by EventType (same logic behind insights)
SELECT EventType, COUNT(*) AS TotalCount
FROM analytics.PageEvents
GROUP BY EventType
ORDER BY TotalCount DESC;

-- 6. Count distinct viewers (Reach) per Post
SELECT ContentId, COUNT(DISTINCT COALESCE(ActorId, SessionId)) AS UniqueReach
FROM analytics.PageEvents
WHERE ContentType = 'Post' AND ContentId IS NOT NULL
GROUP BY ContentId;

-- 7. JOIN BlogPosts with Categories (LEFT JOIN keeps posts with no category)
SELECT p.Title, p.Status, c.Name AS CategoryName, p.ViewsCount, p.LikesCount
FROM dbo.BlogPosts p
LEFT JOIN dbo.Categories c ON p.CategoryId = c.Id
ORDER BY p.CreatedAt DESC;

-- 8. Count comments per post
SELECT p.Title, COUNT(cm.Id) AS CommentCount
FROM dbo.BlogPosts p
LEFT JOIN dbo.Comments cm ON cm.PostId = p.Id
GROUP BY p.Title
ORDER BY CommentCount DESC;

-- 9. Trace everything for ONE CorrelationId across all 3 analytics tables
DECLARE @CorrId NVARCHAR(128) = 'PASTE-A-REAL-CORRELATION-ID-HERE';
SELECT 'Log' AS TableName, Message AS Detail, Timestamp FROM analytics.OperationLogs WHERE CorrelationId = @CorrId
UNION ALL
SELECT 'Audit', EntityName + ' - ' + Operation, Timestamp FROM analytics.CrudAuditLogs WHERE CorrelationId = @CorrId
UNION ALL
SELECT 'Event', EventType + ' ' + Path, Timestamp FROM analytics.PageEvents WHERE CorrelationId = @CorrId
ORDER BY Timestamp;

-- 10. Date range filter (last 7 days)
SELECT EventType, COUNT(*) AS Last7DaysCount
FROM analytics.PageEvents
WHERE Timestamp >= DATEADD(DAY, -7, SYSUTCDATETIME())
GROUP BY EventType;

-- 11. Safe UPDATE practice using a transaction (ROLLBACK undoes it)
BEGIN TRANSACTION;
UPDATE dbo.BlogPosts SET Summary = 'Temp Test Summary' WHERE Title LIKE 'E2E Test Post%';
SELECT Title, Summary FROM dbo.BlogPosts WHERE Title LIKE 'E2E Test Post%';
ROLLBACK TRANSACTION;

-- 12. View indexes on analytics.PageEvents
EXEC sp_helpindex 'analytics.PageEvents';
```

---

## 4. Structured Debugging Framework (Area C)

Whenever something breaks, follow these **5 steps before asking for help**:

1. **Read the exact error message** — copy the error code (e.g., `NU1605`, `MSB3027`, `401`, `404`, `500`) and the first line mentioning *your* file.
2. **Locate the exact layer** — is it Build/NuGet, Startup/DI, Authentication, Controller, EF Core/SQL, or Network?
3. **Check logs & data** — look at the console output, `analytics.OperationLogs`, and SSMS table contents.
4. **Form 1 hypothesis & test it** — change one thing at a time, rebuild, and re-test.
5. **Write down the root cause & fix** (1 sentence each) — this builds real engineering memory.

### Real Issues From This Project (Practice Explaining Each One)
| Error / Symptom | Root Cause | Fix |
| --- | --- | --- |
| `404` on `/Users` | Controller had `[Route("User")]` (singular) | Match route name (`/Users` and `/User`) |
| `NU1605` (10.0.14 vs 10.0.15) | SDK hard-pinned `System.Security.Cryptography.Pkcs` `10.0.14` | Use lowest baseline in SDK or upgrade version in host app |
| `sqllocaldb` not recognized | SSMS was installed, not the LocalDB engine | Install SQL Server 2022 Express LocalDB (`SqlLocalDB.msi`) |
| `msiexec` exit code `1603` | Silent MSI ran without Administrator rights | Run installer in **Administrator PowerShell** |
| `MSB3027` file locked | App was still running and locking `*.exe` | Stop running app (`Ctrl+C`), then rebuild |
| `null` `CorrelationId` / `UserId` / `RequestPath` | `RequestLogContext.Push(...)` was never called; `AnalyticsLogSink` hardcoded `null` | Push `RequestLogContext` in `StartupFilter` & read it in `AnalyticsLogSink` |
| `likes: 2` instead of `1` | Case-insensitive dictionary looked up both `"Like"` and `"like"` | Remove duplicate casing entries from `CountOf(...)` |
| `FromDate` returned wrong logs | Used `<= FromDate` instead of `>= FromDate` | Change operator to `>=` |

---

## 5. Pre-WIP Testing Checklist (Area D)

**Never mark a task "Completed" until every box below is checked:**

### Build & Database
- [ ] `dotnet build` succeeds with **0 errors**
- [ ] EF Core migrations apply cleanly on a database (`dotnet ef database update`)
- [ ] Verified tables exist in SSMS (`dbo.*` and `analytics.*`)

### API Functional Tests (Valid **and** Invalid Inputs)
- [ ] `GET /health` returns `200 OK`
- [ ] `POST /api/auth/login` with **wrong password** returns `401 Unauthorized`
- [ ] `POST /api/auth/login` with **valid password** returns `200 OK` with JWT
- [ ] Protected route (`POST /api/posts`) **without token** returns `401 Unauthorized`
- [ ] `POST /api/categories` and `POST /api/posts` return `201 Created`
- [ ] `GET /api/posts/{id}` with **invalid/missing Guid** returns `404 Not Found`
- [ ] `GET /api/posts/{id}`, `PATCH /api/posts/{id}`, `POST .../like`, `/share`, `/save`, `/comments` work and persist in SQL
- [ ] Waited ~3 seconds and verified rows in:
  - [ ] `GET /analytics/logs`
  - [ ] `GET /analytics/audits` (`actorId`, `correlationId`, `recordId`, `changesJson` populated)
  - [ ] `GET /analytics/page-events` (`contentType`, `contentId`, `eventType`, `durationMs` populated)
  - [ ] `GET /analytics/insights/content?contentType=Post&contentId=<id>` (counts match actual actions — **no double-counting**)
  - [ ] `GET /analytics/insights/growth?days=7`
  - [ ] `GET /analytics/insights/top-content?days=30&topCount=5`
  - [ ] `GET /analytics/schema`
- [ ] Verified secret redaction (`password`, `token`, `apiKey` show `***REDACTED***`, never plain text)

---

## 6. Weekly WIP Report Template (Area E — Accountability & Ownership)

Use this **honest, exact** format every week so your WIP always matches reality:

```markdown
### Weekly WIP — [Your Name] — [Date]

#### 1. Completed & Tested
- [Task name]
  - What changed: [1 sentence]
  - How tested: [e.g., Swagger + SSMS, verified 201/200/401/404 and DB rows]
  - Branch / Commit: [e.g., feature/central-analytics-sdk-part3-content-nuget @ 7661f61]

#### 2. Code Written (Pending Testing / Blocked)
- [Task name] — Status: [exact reason, e.g., waiting for LocalDB/SQL Server]

#### 3. Bugs Found & Fixed
- [Symptom] → Root cause: [cause] → Fix: [fix]

#### 4. Key Concepts Practiced This Week
- [e.g., SQL JOINs & GROUP BY on BlogApiDb, EF Core SaveChangesInterceptor, Channel<T>]

#### 5. Next Week's Plan
- [Concrete, measurable tasks]
```

> **If you don't know an answer during a review:**  
> Never guess! Say: *"I'm not 100% sure right now — let me check how it works and get back to you within the hour with a tested answer."* Then actually follow through.

---

## 7. Final PIP Exit Criteria Self-Check (15 January 2027)

Before your final evaluation, verify you can do **all 7 independently**:

- [ ] **1.** Explain basic C#, OOP, ASP.NET Core, and EF Core concepts clearly in your own words.
- [ ] **2.** Write and run SQL queries (`SELECT`, `WHERE`, `JOIN`, `GROUP BY`, `COUNT`, `DISTINCT`, `UPDATE`, `DELETE`, `INDEX`) in SSMS.
- [ ] **3.** Implement an assigned feature end-to-end and demo it live.
- [ ] **4.** Walk through every file you wrote and explain *why* it works.
- [ ] **5.** Read error messages/logs, find the root cause, and fix common issues independently.
- [ ] **6.** Test valid and invalid cases thoroughly **before** reporting a task done.
- [ ] **7.** Report accurate WIP status and take full ownership of your tasks.
