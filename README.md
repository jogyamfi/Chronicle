# Chronicle

Chronicle is a single-user, local-first web application for writing and organizing novels and long-form fiction. It provides a binder-style manuscript structure (Books → Parts → Chapters → Scenes), a distraction-friendly Markdown editor with auto-save, rich metadata (characters, locations, plot threads, tags, notes, timeline), full-text search, revision snapshots, writing statistics, and manuscript export to PDF, EPUB, DOCX, and Markdown.

It runs entirely on your machine against a local database (SQLite by default, with optional PostgreSQL or SQL Server) — no accounts, no cloud, no internet required at runtime.

> New to Chronicle? See the [User Guide](USER_GUIDE.md) for a walkthrough of the features and how to use the site.

## Tech stack

- ASP.NET Core 8 Razor Pages (single-user, no authentication)
- EF Core 8 with a configurable database provider: SQLite (default), PostgreSQL, or SQL Server (per-provider migrations)
- Markdig (Markdown rendering), EasyMDE (editor)
- HTMX for partial updates and auto-save
- Full-text search: SQLite FTS5, PostgreSQL `tsvector`, or a portable LIKE fallback on SQL Server
- QuestPDF (PDF), DocumentFormat.OpenXml (DOCX), hand-rolled EPUB, DiffPlex (snapshot diffs)
- Bootstrap 5, Chart.js

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- (Optional) EF Core CLI tools for migrations:

  ```powershell
  dotnet tool install --global dotnet-ef
  ```

## Getting started

From the repository root:

```powershell
# 1. Create / update the local database (SQLite is the default provider)
dotnet ef database update -p src/Chronicle.Migrations.Sqlite -s src/Chronicle.Migrations.Sqlite

# 2. Run the app
dotnet run --project src/Chronicle.Web
```

To use PostgreSQL or SQL Server instead, see [Database providers](#database-providers) below.

By default the app listens on:

- HTTP: <http://localhost:5000>
- HTTPS: <https://localhost:7132>

Open the site in your browser, create a Book, and start writing.

## Configuration

Settings live in [`src/Chronicle.Web/appsettings.json`](src/Chronicle.Web/appsettings.json) and can be overridden per-environment (e.g. `appsettings.Development.json`), by environment variables, or by command-line arguments.

### Database provider

Chronicle can run on **SQLite** (default), **PostgreSQL**, or **SQL Server**. Select the
provider with `Database:Provider` and point the matching connection string at your database:

```json
{
  "Database": {
    "Provider": "Sqlite"
  },
  "ConnectionStrings": {
    "Chronicle_Sqlite": "Data Source=chronicle.db",
    "Chronicle_Postgres": "Host=localhost;Port=5432;Database=chronicle;Username=postgres;Password=postgres",
    "Chronicle_SqlServer": "Server=(localdb)\\MSSQLLocalDB;Database=Chronicle;Trusted_Connection=True;TrustServerCertificate=True"
  }
}
```

`Provider` accepts `Sqlite`, `Postgres`, or `SqlServer`. Only the connection string for the
active provider is used. See [Database providers](#database-providers) for the per-provider
`dotnet ef` commands and current support status.

For SQLite, `Data Source` may be any path relative to the app content root or an absolute
path, for example `Data Source=C:\Users\me\Documents\Chronicle\chronicle.db`.

### Port

Set the listening URL(s) when running:

```powershell
dotnet run --project src/Chronicle.Web --urls "http://localhost:8080"
```

Or edit the profiles in [`src/Chronicle.Web/Properties/launchSettings.json`](src/Chronicle.Web/Properties/launchSettings.json).

### Backups

When running on **SQLite**, Chronicle automatically snapshots the database (using SQLite's online-backup API) to a timestamped file on **application start** and **graceful shutdown**. On PostgreSQL and SQL Server this automatic backup is skipped (the app logs a reminder to use native tooling such as `pg_dump` or `BACKUP DATABASE`). Configure this under the `Backup` section:

```json
{
  "Backup": {
    "Enabled": true,
    "Directory": "backups",
    "MaxBackups": 10
  }
}
```

- `Enabled` — turn automatic backups on/off.
- `Directory` — backup folder, relative to the app content root or an absolute path.
- `MaxBackups` — number of most-recent backups to keep; older files are pruned.

Backup files are named `chronicle-YYYYMMDD-HHMMSS-<trigger>.db`. To restore, stop the app and copy the desired backup over your active SQLite database file (the path from the `Chronicle_Sqlite` connection string).

> Tip: For extra safety, periodically copy the database file (and the `backups` folder) to external storage.

## Database providers

Chronicle keeps one migrations project per provider under `src/`:
`Chronicle.Migrations.Sqlite`, `Chronicle.Migrations.Postgres`, and
`Chronicle.Migrations.SqlServer`. Run `dotnet ef` against the project that matches your
`Database:Provider` (each migrations project is also its own EF startup project):

```powershell
# SQLite (default)
dotnet ef database update -p src/Chronicle.Migrations.Sqlite -s src/Chronicle.Migrations.Sqlite

# PostgreSQL
dotnet ef database update -p src/Chronicle.Migrations.Postgres -s src/Chronicle.Migrations.Postgres

# SQL Server
dotnet ef database update -p src/Chronicle.Migrations.SqlServer -s src/Chronicle.Migrations.SqlServer
```

Pass `--connection "<connection string>"` to target a specific database, and use
`dotnet ef migrations add <Name> -p <project> -s <project>` to add a migration for a provider
(a model change must be added to all three projects).

Ready-to-run DDL scripts for all three providers are also checked in under
[`sql/`](sql): [`sql/chronicle-sqlite.sql`](sql/chronicle-sqlite.sql),
[`sql/chronicle-postgres.sql`](sql/chronicle-postgres.sql), and
[`sql/chronicle-sqlserver.sql`](sql/chronicle-sqlserver.sql). Apply one to an empty database
to create every object (the SQL Server script includes the cascade adjustments described
below).

| Provider   | Status | Full-text search | Auto-backup |
|------------|--------|------------------|-------------|
| SQLite     | Default, verified | FTS5 (ranked snippets) | Online-backup API |
| PostgreSQL | Migrations + SQL script generated (not runtime-verified here) | `tsvector` + GIN (`ts_headline`) | Use `pg_dump` |
| SQL Server | SQL script verified; EF migration needs cascade edits | Portable LIKE fallback | Use `BACKUP DATABASE` |

> **SQL Server cascade note:** the EF model uses cascade-delete relationships that form
> multiple cascade paths to the same table, which SQL Server rejects (error 1785), so the
> generated EF `InitialCreate` migration does not apply cleanly. The checked-in
> [`sql/chronicle-sqlserver.sql`](sql/chronicle-sqlserver.sql) script fixes this by switching
> the redundant paths to `ON DELETE NO ACTION` (the primary `Book → Part → Chapter → Scene`
> cascade is preserved). As a result, on SQL Server deleting a *secondary* parent that still
> has dependents (a tag/plot thread in use, a character/location referenced by a scene, a
> scene/character/location referenced by a timeline event, or a part that still has chapters)
> is blocked until those rows are removed or reassigned.

## Project structure

```
Chronicle.sln
documentation/                       Implementation plan and product prompt
src/Chronicle.Web/
  Data/                              AppDbContext + design-time factory
  Models/                            Entity classes
  Pages/                             Razor Pages (Books, Binder, Scenes, Search, Export, ...)
  Services/                          Domain services (search, snapshots, stats, export, backups, ...)
  Configuration/                     Database provider options & registration
  TagHelpers/                        Markdown tag helper
  ViewComponents/                    Binder, notes, tag editor, scene links
  wwwroot/                           Static assets (css, js, client libraries, uploads)
src/Chronicle.Migrations.Sqlite/     EF Core migrations for SQLite
src/Chronicle.Migrations.Postgres/   EF Core migrations for PostgreSQL
src/Chronicle.Migrations.SqlServer/  EF Core migrations for SQL Server
```

## Data & privacy

All content is stored locally in your configured database and the `wwwroot/uploads` folder (cover images). Nothing is sent off your machine.
