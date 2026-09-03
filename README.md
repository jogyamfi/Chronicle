# Chronicle

Chronicle is a local-first web application for writing and organizing novels and long-form fiction. It provides a binder-style manuscript structure (Books → Parts → Chapters → Scenes), a distraction-friendly Markdown editor with auto-save, rich metadata (characters, locations, plot threads, tags, notes, timeline), full-text search, revision snapshots, writing statistics, and manuscript export to PDF, EPUB, DOCX, and Markdown.

It runs against a local database (SQLite by default, with optional PostgreSQL or SQL Server). Every book belongs to a workspace, and every workspace has one or more member users; sign-in is via social providers (Google, Microsoft, Apple, Facebook, X, LinkedIn) or a locally-configured administrator credential, and Chronicle never stores a password for a social account.

> New to Chronicle? See the [User Guide](USER_GUIDE.md) for a walkthrough of the features and how to use the site.

## Tech stack

- ASP.NET Core 8 Razor Pages with cookie authentication and social sign-in (Google, Microsoft, Apple, Facebook, X, LinkedIn)
- EF Core 8 with a configurable database provider: SQLite (default), PostgreSQL, or SQL Server (per-provider migrations)
- ASP.NET Core rate limiting on the sign-in/provisioning path; Data Protection keys persisted in the database (survive restarts and redeploys)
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

Every page requires signing in, so before you can use the app you need at least one working
sign-in method — either a social provider or the built-in local admin credential. See
[Authentication](#authentication) below to configure one. Once signed in, a starter book is
created automatically in your personal workspace.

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

Auth cookies are encrypted/validated with keys stored in the `DataProtectionKeys` table (see
[Authentication](#authentication)), so restoring an older backup also restores older keys —
anyone signed in against a newer backup will be signed out.

### Authentication

Chronicle delegates sign-in to social providers and never stores a password for a social
account. Configure the `Authentication` section (put real secrets in user-secrets or
environment variables — never in the committed `appsettings.json`):

```json
{
  "Authentication": {
    "RegistrationMode": "Open",
    "AllowedEmailDomains": [],
    "FirstUserBecomesAdmin": true,
    "Providers": {
      "Google": { "ClientId": "", "ClientSecret": "" },
      "Microsoft": { "ClientId": "", "ClientSecret": "" },
      "Facebook": { "ClientId": "", "ClientSecret": "" },
      "X": { "ClientId": "", "ClientSecret": "" },
      "LinkedIn": { "ClientId": "", "ClientSecret": "" }
    },
    "Apple": { "ClientId": "", "TeamId": "", "KeyId": "", "PrivateKey": "" },
    "LocalAdmin": {
      "Enabled": false,
      "Email": "admin@localhost",
      "DisplayName": "Local Admin",
      "PasswordHash": ""
    }
  }
}
```

- **Providers** — a provider's sign-in button only appears once its `ClientId` is set, so a
  dev machine with a single provider configured still boots. Register the app in each
  provider's developer console to get a client id/secret. Apple additionally needs `TeamId`,
  `KeyId`, and the contents of the `.p8` private key (`PrivateKey`) — its short-lived
  client-secret JWT regenerates automatically, but you should rotate the underlying `.p8` key
  roughly every 6 months.
- **RegistrationMode** — `Open` (default: first sign-in auto-creates an account), `InviteOnly`,
  `ApprovalRequired` (new accounts wait for an admin to approve them), or `Closed` (only
  existing accounts may sign in).
- **AllowedEmailDomains** — an optional allow-list; when non-empty, a login with no email
  (X, some Facebook accounts) or a disallowed domain is rejected.
- **FirstUserBecomesAdmin** — the first account ever created is granted admin rights, which
  unlocks `/Admin/Users` for approving, disabling, and re-enabling other accounts.
- **LocalAdmin** — an optional password-based break-glass account, for local development or
  for admin recovery when no social provider is configured or reachable. Generate the password
  hash with:

  ```powershell
  dotnet run --project src/Chronicle.Web -- hash-password
  ```

  then set `LocalAdmin:Enabled` to `true` and put the hash in `LocalAdmin:PasswordHash` (via
  user-secrets/environment variables). A password field then appears on the sign-in page.

Every account gets its own personal workspace on first sign-in — all of its books and their
content live there. From `/Account/Manage`, a signed-in user can rename their profile,
link/unlink additional providers (never the last one), export all of their books, or
permanently delete their account and everything in a workspace they solely own.

### Limits and rate limiting

Public sign-up is an abuse surface, so two mitigations are on by default:

- `WorkspaceLimits:MaxBooksPerWorkspace` (default `200`) caps how many books a single
  workspace can hold.
- `/Account/*` (sign-in, OAuth callback, provisioning) is rate-limited to 10 requests per
  minute per IP address; requests over that return `429 Too Many Requests`.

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

> **Recommended provider for multi-user deployments:** SQLite is fine for single-user/desktop
> use and local development (WAL mode and an explicit busy timeout are enabled automatically),
> but a single-file, single-writer database is a poor fit for multiple concurrent authors.
> **Use PostgreSQL** for any deployment where more than one person will be signed in and
> writing at the same time.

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
  Models/                            Entity classes (Book/Chapter/Scene/... plus User, Workspace, WorkspaceMember, Invitation)
  Pages/                             Razor Pages (Books, Binder, Scenes, Search, Export, ...)
    Account/                        Sign-in (social + local admin), profile, linked providers, delete account
    Admin/Users/                    Approve/disable/re-enable accounts (admin-only)
  Services/                          Domain services (search, snapshots, stats, export, backups, provisioning, ...)
  Configuration/                     Database, authentication, and workspace-limit options & registration
  TagHelpers/                        Markdown tag helper
  ViewComponents/                    Binder, notes, tag editor, scene links
  wwwroot/                           Static assets (css, js, client libraries, uploads)
src/Chronicle.Migrations.Sqlite/     EF Core migrations for SQLite
src/Chronicle.Migrations.Postgres/   EF Core migrations for PostgreSQL
src/Chronicle.Migrations.SqlServer/  EF Core migrations for SQL Server
tests/Chronicle.Tests/               xUnit tests (services, authentication, account deletion)
```

## Data & privacy

Manuscript content is stored locally in your configured database and the `wwwroot/uploads` folder (cover images). Account sign-in delegates to whichever social provider you choose (Chronicle never sees or stores your password there); see the in-app [Privacy](/Privacy) and [Terms](/Terms) pages for what a given instance stores.
