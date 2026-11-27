# Plant Maintenance — C#/.NET practice exercise

A small internal web app for tracking equipment maintenance work orders at a manufacturing plant. It's built to practice for a C#/.NET technical interview: the `main` branch has ten tickets waiting in [TICKETS.md](TICKETS.md).

| Part | Tech |
|---|---|
| API | ASP.NET Core (.NET 10) Web API with controllers, a service layer registered through dependency injection |
| Data | EF Core 10 on SQL Server **LocalDB**, or **SQLite** when LocalDB isn't installed. Separate migrations for each. |
| Tests | xUnit, with an in-memory SQLite database and a fake clock |
| Client | React + TypeScript, built with Vite |

The domain has three related entities: **Equipment** (50 machines across six lines), **Technician** (14 people), and **WorkOrder**, which belongs to one piece of equipment and optionally one technician. On first run in Development, the API seeds about two years of history (150,000 work orders).

## Branches

- **`main`**: the practice starting point. Read [TICKETS.md](TICKETS.md) and work through them.
- **`solution`**: the fully working version, plus `ANSWERS.md` with the cause, fix and verification for every ticket. Don't look until you've finished. Afterwards, `git diff main solution` shows every fix.

## What to install (once)

1. **Visual Studio 2026** (Community is fine). In the installer, select the **ASP.NET and web development** workload. That brings the .NET 10 SDK. On the **Individual components** tab, make sure **SQL Server Express LocalDB** is ticked. (If it isn't installed, the app falls back to SQLite automatically, so LocalDB is optional.)
2. **Node.js 22 or later** (LTS) from nodejs.org, for the React client.
3. **Git**.

Visual Studio 2022 can't open .NET 10 projects, so it has to be 2026.

## Run it in Visual Studio

1. Open **`PlantMaintenance.sln`**.
2. Set **PlantMaintenance.Api** as the startup project (right-click → *Set as Startup Project*). Make sure the launch profile next to the green ▶ button is **http**.
3. Press **F5**. The API listens on **http://localhost:5080**. The first run creates the database, applies migrations and seeds data, which takes 20–60 seconds. Watch the console for `Seeding finished` and `Now listening on`.
   - The console's first lines say which database it picked: `Database provider: SqlServer` (LocalDB) or `Sqlite`.
   - A browser opens on the dashboard endpoint's JSON. That's expected.
4. Start the client. Open **View → Terminal** in Visual Studio and run:
   ```
   cd client
   npm install
   npm run dev
   ```
   Then open **http://localhost:5173**.

**Trying the API directly:** open `src/PlantMaintenance.Api/PlantMaintenance.Api.http` and click **Send request** above any request. **View → Other Windows → Endpoints Explorer** lists every endpoint. The OpenAPI document is at http://localhost:5080/openapi/v1.json.

**Tests:** **Test → Run All Tests** (Test Explorer), or `dotnet test` from the repo root.

## Run it from the command line instead

```
dotnet run --project src/PlantMaintenance.Api --launch-profile http
```
```
cd client && npm install && npm run dev
```
```
dotnet test
```

## The database

`Database:Provider` in `src/PlantMaintenance.Api/appsettings.json` controls which database is used:

| Value | Meaning |
|---|---|
| `Auto` (default) | LocalDB if it's installed on this machine, otherwise SQLite |
| `SqlServer` | Always LocalDB, using `ConnectionStrings:SqlServer` |
| `Sqlite` | Always SQLite, in the file `src/PlantMaintenance.Api/plant-maintenance.db` |

You can also override it without editing files, by setting the environment variable `Database__Provider=Sqlite`.

- **Look at the data:** in Visual Studio, **View → SQL Server Object Explorer** → `(localdb)\MSSQLLocalDB` → `PlantMaintenance`. For SQLite, open the `.db` file with any SQLite browser.
- **Start over with fresh data:** stop the API, then delete the LocalDB database (SQL Server Object Explorer → right-click → Delete, or `dotnet ef database drop --context SqlServerDbContext`) or delete the `.db` file. The next run recreates and reseeds it.
- **Smaller seed:** set `Seed:WorkOrderCount` in `appsettings.Development.json` (default 150000), then reset the database.

### Migrations

There's one `DbContext` subclass per database, each with its own migrations folder:

| Database | Context | Folder |
|---|---|---|
| LocalDB | `SqlServerDbContext` | `Data/Migrations/SqlServer` |
| SQLite | `SqliteDbContext` | `Data/Migrations/Sqlite` |

The API applies pending migrations when it starts. To add a migration, do it for **both** contexts.

**Visual Studio: Tools → NuGet Package Manager → Package Manager Console** (with Default project = `PlantMaintenance.Api`):
```
Add-Migration <Name> -Context SqlServerDbContext -OutputDir Data/Migrations/SqlServer
Add-Migration <Name> -Context SqliteDbContext -OutputDir Data/Migrations/Sqlite
```

**Command line** (the `dotnet-ef` tool is pinned in `dotnet-tools.json`):
```
dotnet tool restore
dotnet ef migrations add <Name> --context SqlServerDbContext --output-dir Data/Migrations/SqlServer --project src/PlantMaintenance.Api
dotnet ef migrations add <Name> --context SqliteDbContext --output-dir Data/Migrations/Sqlite --project src/PlantMaintenance.Api
```

## Project layout

```
PlantMaintenance.sln
src/PlantMaintenance.Api/
  Controllers/        HTTP endpoints (thin: map service results to status codes)
  Services/           business logic and queries, registered in Program.cs
  Domain/             entities, enums, and the work order status rules
  Contracts/          request and response types (DTOs)
  Data/               DbContexts, provider selection, seed data, migrations
tests/PlantMaintenance.Api.Tests/
client/               React + TypeScript (Vite)
```

## Troubleshooting

- **Package restore fails with "Unable to resolve" errors:** the repo's `nuget.config` adds nuget.org, so this usually means no internet access or a proxy. Try `dotnet restore` from the terminal to see the full error.
- **Port 5080 or 5173 already in use:** stop the other process, or change `applicationUrl` in `Properties/launchSettings.json`. If you change the API port, also change `client/.env.development`.
- **LocalDB errors at startup:** set `Database:Provider` to `Sqlite` to rule LocalDB out.
- **HTTPS:** not used. Everything runs on plain HTTP locally.
