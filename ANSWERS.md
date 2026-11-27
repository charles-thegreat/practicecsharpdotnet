# Answers

The cause, the fix and how to confirm it for each ticket in [TICKETS.md](TICKETS.md). Line numbers refer to the files as they are on `main`. To see every fix at once, run `git diff main solution`.

Each answer ends with **Interview angle**: the concept the ticket exercises and how you'd talk about it.

---

## PM-101 · API won't start — DI lifetime (captive dependency)

**Cause:** `Program.cs:13` registers `ITechnicianService` as a **Singleton**, but `TechnicianService` depends on `AppDbContext`, which `AddDbContext` registers as **Scoped**. In Development, ASP.NET Core validates the container when `builder.Build()` runs and throws:

> Cannot consume scoped service 'AppDbContext' from singleton 'ITechnicianService'.

**Fix:**
```csharp
builder.Services.AddScoped<ITechnicianService, TechnicianService>();
```

**Confirm:** F5 → the console reaches `Now listening on: http://localhost:5080`, and `GET /api/technicians` returns 14 technicians.

**Interview angle:** A service may only depend on services that live at least as long as it does (Singleton → Singleton only; Scoped → Scoped or Singleton; Transient → anything). If this ran in Production, where the check is off by default, the singleton would hold one `DbContext` for the whole process. The context isn't thread-safe, so concurrent requests would collide, and its change tracker would serve stale data and grow forever. The check (`ValidateScopes` / `ValidateOnBuild`) runs only in Development. You can turn it on everywhere in `builder.Host.UseDefaultServiceProvider(...)`.

---

## PM-102 · "Failed to fetch" — CORS origin doesn't match

**Cause:** `appsettings.Development.json:9` lists the allowed origin as `"http://localhost:5173/"`, **with a trailing slash**. A browser's `Origin` header is scheme + host + port with no path or slash (`http://localhost:5173`), and the CORS middleware compares them as strings. Nothing matches, so the API never sends `Access-Control-Allow-Origin`, and the browser blocks the JavaScript from reading the response. Opening the URL directly works because a top-level navigation isn't a cross-origin `fetch`, so CORS doesn't apply.

**Fix:**
```json
"AllowedOrigins": [ "http://localhost:5173" ]
```

**Confirm:** Reload the client; data loads. In dev tools → Network, the response has `Access-Control-Allow-Origin: http://localhost:5173`. From a terminal:
```
curl -i http://localhost:5080/api/equipment -H "Origin: http://localhost:5173"
```
shows the header.

**Interview angle:** CORS is enforced by the **browser**, not the server. The server only states which origins may read its responses, and tools like curl or Postman ignore it. Before a "non-simple" request (`PUT`, JSON body), the browser sends an **OPTIONS preflight**. In the dev tools console, the error explains exactly which header was missing. Alternatives to CORS: a dev-server proxy (Vite `server.proxy`), or serving the client and API from the same origin in production.

---

## PM-103 · Failing test — lifted comparison on `int?`

**Cause:** `Domain/WorkOrderRules.cs:29`:
```csharp
if (to == WorkOrderStatus.InProgress && technicianId <= 0)
```
`technicianId` is an `int?`. With a nullable operand, C# "lifts" the comparison operators: **any comparison involving `null` (`<`, `<=`, `>`, `>=`) is `false`**. So `null <= 0` is false, the guard never fires for an unassigned work order, and the transition is allowed. The compiler doesn't warn.

**Fix:**
```csharp
if (to == WorkOrderStatus.InProgress && technicianId is null)
```
(If you also want to reject non-positive ids: `technicianId is null or <= 0`.)

**Confirm:** `dotnet test` → 22 passed, 0 failed. In the app, **Start work** on an unassigned work order shows "Assign a technician before starting work." (409).

**Interview angle:** The test was right and the code was wrong, so read a failing test before "fixing" it. Know the lifted-operator rules: `==`/`!=` with null behave intuitively (`null == null` is true); the ordering operators return false. Pattern matching (`is null`, `is > 0`) says exactly what you mean.

---

## PM-104 · Work order details give 500 — related data not loaded

**Cause:** `Services/WorkOrderService.cs:53`, `GetAsync`:
```csharp
var workOrder = await db.WorkOrders.FindAsync([id], ct);
```
`FindAsync` loads only the `WorkOrders` row. EF Core doesn't load navigation properties unless you ask (`Include`), and lazy loading isn't enabled. `ToDetail` (line 164) then reads `w.Equipment.Id` → `Equipment` is `null` → **`NullReferenceException`** → 500. The nullable-reference-types analysis doesn't catch it because entity navigations are declared `= null!`.

Create, assign and status changes don't fail, because those paths load the work order with `Include(...)` (`LoadTrackedAsync`), or already have the equipment in hand.

**Fix:**
```csharp
var workOrder = await db.WorkOrders
    .AsNoTracking()
    .Include(w => w.Equipment)
    .Include(w => w.Technician)
    .FirstOrDefaultAsync(w => w.Id == id, ct);
```

**Confirm:** Clicking any row shows its details. `GET /api/work-orders/1` returns 200 with `equipment` and `technician` filled in; an unknown id still returns 404.

**Interview angle:** The three ways to load related data: **eager** (`Include`), **explicit** (`Entry(x).Reference(...).LoadAsync()`), and **lazy** (proxies, off by default; risk of N+1). `FindAsync` checks the change tracker first and can't take `Include`. A projection (`Select` into a DTO) is often better still: it loads only the columns you need, with no tracking.

---

## PM-105 · Paging skips the first page

**Cause:** `Services/WorkOrderService.cs:43`:
```csharp
.Skip(query.Page * query.PageSize)
```
Pages are **1-based** (`Page` defaults to 1, and validation requires ≥ 1). Page 1 skips the first 20 rows, so the newest work orders never appear, a filter with fewer than 20 matches shows nothing, and the last page is past the end. The count is right because it runs before paging, which is why the pager and the table disagree.

**Fix:**
```csharp
.Skip((query.Page - 1) * query.PageSize)
```

**Confirm:** `GET /api/work-orders?page=1&pageSize=5` starts with the newest work order. Open + Critical shows the same number of rows as the pager says, and the last page has rows.

**Interview angle:** Off-by-one in paging is a classic. Also mention that `Skip`/`Take` needs a **deterministic `OrderBy`** (here `ReportedAt` then `Id` as a tie-breaker), or rows can repeat or vanish between pages. Offset paging gets slow at very deep pages; **keyset (cursor) paging** (`WHERE ReportedAt < @last ...`) avoids that.

---

## PM-106 · Repair time too low — `TimeSpan.Hours` vs `TotalHours`

**Cause:** `Services/ReportService.cs:71` and `:77`:
```csharp
(w.CompletedAt - w.ReportedAt).Hours
```
`TimeSpan.Hours` is the **hours component** (0–23) of the duration, not the total. A 3-day-5-hour repair contributes 5. Averages land around 11 and can never pass 23.

**Fix:** use `.TotalHours` in both places:
```csharp
Math.Round(g.Average(w => (w.CompletedAt - w.ReportedAt).TotalHours), 1)
...
Math.Round(completed.Average(w => (w.CompletedAt - w.ReportedAt).TotalHours), 1)
```

**Confirm:** The plant average for 90 days becomes about 55 h, with per-machine values roughly 45–65 h. A regression test helps: a `ReportService` test with one work order that took 50 hours should report 50.0.

**Interview angle:** `Days`/`Hours`/`Minutes`/`Seconds` are components; `TotalDays`/`TotalHours`/... are the whole duration as a `double`. The same trap exists with `.Minutes`. Also worth saying: this report pulls a projection (only the needed columns) for the period and then calculates in C#, which is fine for a few thousand rows. Date arithmetic inside the SQL query would need provider-specific functions (`EF.Functions.DateDiffHour` is SQL Server only), and this app runs on two providers.

---

## PM-107 · Feature: validate new work orders

**Changes:**

1. **Title length:** `Contracts/WorkOrderContracts.cs:58`, the attribute on `CreateWorkOrderRequest.Title`:
   ```csharp
   [Required, StringLength(200, MinimumLength = 5)]
   ```
   `[ApiController]` checks this automatically and returns a 400 `ValidationProblemDetails` before the action runs.

2. **Due date not in the past:** this needs "today", which comes from the injected clock, so it belongs in the service rather than in an attribute. In `WorkOrderService.CreateAsync` (line 57), after the equipment check:
   ```csharp
   var today = PlantClock.Today(clock);
   if (request.DueDate is { } due && due < today)
   {
       return ServiceResult<WorkOrderDetail>.Invalid(nameof(request.DueDate), "The due date can't be in the past.");
   }
   ```
   `ApiControllerBase.FromResult` already turns `Invalid` into the same 400 `errors` format, keyed by field.

3. **Field-level messages in the client:** `ApiError.fieldErrors` already holds the API's `errors` object. Add a helper that matches keys case-insensitively (the API sends `Title`, `DueDate`):
   ```ts
   errorsFor(field: string): string[] {
     const key = Object.keys(this.fieldErrors).find((k) => k.toLowerCase() === field.toLowerCase())
     return key ? this.fieldErrors[key] : []
   }
   ```
   In `NewWorkOrderForm.tsx`, keep the `ApiError` itself in state (not just its message). Render `error.errorsFor('Title')` and the others under each input, and show the bottom message only when there are no field errors. Optionally add `min={todayIso()}` on the date input so the date picker greys out past dates. The API still has to enforce it, because the browser can be bypassed.

4. **Test:** `Create_rejects_a_due_date_in_the_past`, using the `FakeTimeProvider` so "today" is fixed.

**Confirm:** Submitting "fix" shows the length message under Title; yesterday's date shows "The due date can't be in the past." under Due date; a valid form creates the work order.

**Interview angle:** Validate at the boundary (DataAnnotations or FluentValidation) for shape, and in the service for rules that need state or time. Inject `TimeProvider` instead of calling `DateTime.Now`, so tests are deterministic. Return RFC 9457 problem details so clients can map errors to fields.

---

## PM-108 · Feature: filter by technician, including "Unassigned"

**API:**

1. Add the query parameters to `WorkOrderQuery` (`Contracts/WorkOrderContracts.cs`):
   ```csharp
   public int? TechnicianId { get; init; }
   public bool Unassigned { get; init; }
   ```
2. Filter in `WorkOrderService.ListAsync`, **before** the count and the paging:
   ```csharp
   if (query.Unassigned)
   {
       workOrders = workOrders.Where(w => w.TechnicianId == null);
   }
   else if (query.TechnicianId is { } technicianId)
   {
       workOrders = workOrders.Where(w => w.TechnicianId == technicianId);
   }
   ```
   `w.TechnicianId == null` translates to `IS NULL`. In SQL, `= NULL` never matches, but EF Core translates C#'s `== null` correctly.

**Client:**

1. Add `technicianId?: number` and `unassigned?: boolean` to `WorkOrderFilters` in `api.ts`. `toQuery` already drops `undefined` and `false`.
2. In `WorkOrderList.tsx`: pass `technicians` in from `App.tsx` (it already loads them), add `technician` state, and add a `<select>` with "All technicians", "Unassigned" (a sentinel value) and each technician. Wrap its setter with `filterSetter` so it resets to page 1. Map the value into `technicianId` / `unassigned` in the effect, and **add `technician` to the effect's dependency array**, or changing it won't refetch.

**Test:** add three work orders (two unassigned) and check that `ListAsync(new WorkOrderQuery { Unassigned = true })` returns a count of 2 with all technician names null.

**Confirm:** Unassigned + Open shows only rows saying "Unassigned", and the pager count drops. Picking a technician shows only theirs.

**Interview angle:** Build an `IQueryable` step by step and only run it at the end (`CountAsync`, `ToListAsync`). Every `Where` becomes part of a single SQL query. Explain how null is handled in SQL versus C#. On the React side, mention the effect dependency array (the lint rule `react-hooks/exhaustive-deps` catches a missing dependency) and resetting the page when a filter changes.

---

## PM-109 · Slow dashboard — whole table loaded into memory

**Cause:** `Services/ReportService.cs:16`, `GetDashboardAsync`:
```csharp
var workOrders = await db.WorkOrders
    .Include(w => w.Equipment)
    .Include(w => w.Technician)
    .ToListAsync(ct);
```
Every request pulls **all 150,000 work orders**, joined to equipment and technicians, into memory as **tracked** entities, then counts them in C#. Most of the 2 seconds goes to transferring the rows, building the objects and tracking them, and memory grows accordingly. The app fetches the dashboard after every change, so the whole page feels slow.

**Fix:** let the database do the counting. Only small result sets come back:
```csharp
var today = PlantClock.Today(clock);
var weekAgo = clock.GetUtcNow().UtcDateTime.AddDays(-7);
var open = db.WorkOrders.Where(w => WorkOrderRules.OpenStatuses.Contains(w.Status));

var byStatus = await open.GroupBy(w => w.Status)
    .Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync(ct);
var byPriority = await open.GroupBy(w => w.Priority)
    .Select(g => new { Priority = g.Key, Count = g.Count() }).ToListAsync(ct);
var byLine = await open.GroupBy(w => w.Equipment.Line)
    .Select(g => new CountByKey(g.Key, g.Count())).ToListAsync(ct);
var overdue = await open.CountAsync(w => w.DueDate < today, ct);
var unassigned = await open.CountAsync(w => w.TechnicianId == null, ct);
var completedLastWeek = await db.WorkOrders.CountAsync(
    w => w.Status == WorkOrderStatus.Completed && w.CompletedAt >= weekAgo, ct);

int CountFor(WorkOrderStatus s) => byStatus.FirstOrDefault(x => x.Status == s)?.Count ?? 0;

return new Dashboard(
    CountFor(WorkOrderStatus.Open), CountFor(WorkOrderStatus.InProgress), CountFor(WorkOrderStatus.OnHold),
    overdue, unassigned, completedLastWeek,
    Enum.GetValues<WorkOrderPriority>().Reverse()
        .Select(p => new CountByKey(p.ToString(), byPriority.FirstOrDefault(x => x.Priority == p)?.Count ?? 0))
        .ToList(),
    byLine.OrderByDescending(x => x.Count).ToList());
```
The queries run **one after another**, each awaited. Don't fire them in parallel with `Task.WhenAll`: a `DbContext` doesn't allow concurrent operations, and on SQL Server it throws.

**Confirm:** The `dashboard` request drops from about 2 s to well under 100 ms (after the first call), memory stays flat, and the numbers are identical to before. Note them before changing anything and compare. To see the SQL, set `"Microsoft.EntityFrameworkCore.Database.Command": "Information"` in `appsettings.json` (the base file sets it to `Warning`): you'll see one `SELECT` with no `WHERE` versus several `GROUP BY` / `COUNT` queries.

**Interview angle:** How you diagnose it: measure first (Network tab, `Stopwatch`, logged SQL), find the query that brings everything back, and push filtering and aggregation into SQL. Calling `ToList()` before `Where`/`Count` is the most common EF performance bug. Other tools: `AsNoTracking()` for read-only queries, projecting with `Select` instead of `Include`, indexes (`Status` is indexed here), and caching if the numbers can be a few seconds stale. Mention `Task.WhenAll` against one `DbContext` as a trap.

---

## PM-110 · Feature: downtime minutes (schema change + migration for both providers)

1. **Model:** add to `Domain/WorkOrder.cs`:
   ```csharp
   public int? DowntimeMinutes { get; set; }
   ```
   It's nullable, because existing completed work orders have no value. That way the migration adds a nullable column without inventing data.

2. **Migrations, for both providers** (see the README):
   ```
   dotnet ef migrations add AddDowntimeMinutes --context SqlServerDbContext --output-dir Data/Migrations/SqlServer --project src/PlantMaintenance.Api
   dotnet ef migrations add AddDowntimeMinutes --context SqliteDbContext --output-dir Data/Migrations/Sqlite --project src/PlantMaintenance.Api
   ```
   Each produces `migrationBuilder.AddColumn<int>("DowntimeMinutes", "WorkOrders", nullable: true)`, with type `int` or `INTEGER`. The API applies them at startup.
   *If you add only one:* EF Core 9+ refuses to migrate the other provider at startup ("pending model changes"). The SQLite-based unit tests also fail, because `TestDatabase` runs the real SQLite migrations.

3. **API contract:**
   - `ChangeStatusRequest`: `[Range(0, 60 * 24 * 14)] public int? DowntimeMinutes { get; init; }`
   - `WorkOrderDetail`: add `int? DowntimeMinutes` and map `w.DowntimeMinutes` in `ToDetail`.
   - `EquipmentSummary`: add `int DowntimeMinutesLast90Days`.

4. **Rules** in `WorkOrderService.ChangeStatusAsync`, after the transition check:
   ```csharp
   if (newStatus == WorkOrderStatus.Completed && request.DowntimeMinutes is null)
   {
       return ServiceResult<WorkOrderDetail>.Invalid(
           nameof(request.DowntimeMinutes), "Enter how many minutes the equipment was down (0 if none).");
   }
   ...
   else if (newStatus == WorkOrderStatus.Completed)
   {
       workOrder.CompletedAt = now;
       workOrder.DowntimeMinutes = request.DowntimeMinutes;
   }
   ```

5. **Equipment total**, inside the `Select` in `EquipmentService.ListAsync` (it runs in SQL as a subquery):
   ```csharp
   var since = clock.GetUtcNow().UtcDateTime.AddDays(-90);
   ...
   e.WorkOrders.Where(w => w.CompletedAt >= since).Sum(w => w.DowntimeMinutes ?? 0)
   ```

6. **Client:** add `downtimeMinutes: number | null` to `WorkOrderDetail` and `downtimeMinutesLast90Days: number` to `EquipmentSummary` in `api.ts`, and an optional `downtimeMinutes` argument to `changeStatus`. In `WorkOrderDetailPanel.tsx`, add a number input shown when `Completed` is an allowed next status, pass it with **Complete**, and show "Downtime: N min" in the details. In `EquipmentTable.tsx`, add the column `(minutes / 60).toFixed(1) h`.

7. **Optional:** have `SeedData` fill in downtime for seeded completed work orders, so the column isn't all zeros on a fresh database.

8. **Tests:** completing records the downtime; completing without it is rejected and leaves the status unchanged.

**Confirm:** Restart; the console shows `Applying migration '..._AddDowntimeMinutes'`. Complete a work order with 45 minutes and it shows on the work order and adds 0.8 h on the Equipment page. Completing without a value gives a 400. Then switch to the other provider (`Database__Provider=Sqlite`, or `SqlServer`), delete or drop that database, start the API, and check it also migrates and works.

**Interview angle:** Schema changes go through migrations in source control: review the generated code, and check the SQL with `dotnet ef migrations script`. Make new columns nullable or give them a default, so existing rows stay valid and the change can be deployed while old code is still running (expand, then contract). The **model snapshot** is what `migrations add` compares against. In production, apply migrations as a deploy step (an idempotent script or a migration bundle) rather than at app startup.
