# Plan: Multi-provider database support (SQLite / PostgreSQL / SQL Server)

## Goal
Add support for PostgreSQL and SQL Server alongside the existing SQLite database, with
the ability to switch the active provider via configuration.

## Current state (provider-specific code)
The EF model configuration in `src/Chronicle.Web/Data/AppDbContext.cs` is portable, but
four areas are hard-wired to SQLite:

- **DbContext registration** — `Program.cs` calls `UseSqlite(...)` directly.
- **Full-text search** — the `AddSceneFtsSearch` migration creates a SQLite FTS5 virtual
  table + triggers, and `SearchService` casts to `SqliteConnection` and uses
  `MATCH` / `snippet()` / `rank`, none of which exist in the other engines.
- **Backups** — `DatabaseBackupService` uses the SQLite online-backup API and
  `SqliteConnectionStringBuilder`.
- **Migrations** — EF Core generates provider-specific SQL and cannot share one
  migration set across providers.

## Design decisions
- **Provider selected by config**, not code: a `Database:Provider` key
  (`Sqlite` | `Postgres` | `SqlServer`) plus the matching connection string. One provider
  is active per run; switching means changing config and pointing at that provider's DB.
- **Migrations are per-provider** via one migrations class library per provider.
- **Full-text search is abstracted** behind an interface with a provider-specific
  implementation.
- **Backup is made provider-aware** since the SQLite online-backup API only applies to
  SQLite.

## Phase 1 — Packages & configuration
- Add NuGet refs to `Chronicle.Web.csproj`: `Npgsql.EntityFrameworkCore.PostgreSQL` (8.x)
  and `Microsoft.EntityFrameworkCore.SqlServer` (8.x); keep the SQLite package.
- Extend `appsettings.json`: a `Database:Provider` setting and named connection strings
  (`Chronicle_Sqlite`, `Chronicle_Postgres`, `Chronicle_SqlServer`), or a single
  `Chronicle` string resolved by provider.
- Add a `DatabaseProvider` enum + options binding.

## Phase 2 — Provider-aware DbContext registration
- Replace the hard-coded `UseSqlite(...)` in `Program.cs` with a `switch` on the
  configured provider that calls `UseSqlite` / `UseNpgsql` / `UseSqlServer`, each setting
  `MigrationsAssembly(...)` to that provider's migrations project.
- Audit `AppDbContext.OnModelCreating` for implicit SQLite assumptions (currently only
  `HasMaxLength`/indexes/relationships, which are portable — no changes expected).
  Confirm enum-to-int and `DateTime` mappings behave the same (they do by default).

## Phase 3 — Per-provider migrations
- Create three class libraries: `Chronicle.Migrations.Sqlite`,
  `Chronicle.Migrations.Postgres`, `Chronicle.Migrations.SqlServer`, each referencing the
  model.
- Move the existing SQLite `InitialCreate` + model snapshot into the SQLite project.
- Generate fresh `InitialCreate` migrations for Postgres and SQL Server
  (`dotnet ef migrations add InitialCreate` with the provider active and `-p` pointing at
  the right project).
- A design-time `IDesignTimeDbContextFactory` (or env var) selects the provider during
  `dotnet ef` operations.

## Phase 4 — Full-text search abstraction
- Introduce `ISceneSearchProvider` (returns scene hits + snippet HTML). Refactor
  `SearchService` so the FTS-specific block moves into a `SqliteSceneSearchProvider`.
  Character/Note LIKE search already uses `EF.Functions.Like` and stays shared.
- Implementations:
  - **SQLite:** keep the FTS5 virtual table + triggers (the current `AddSceneFtsSearch`
    migration moves into the SQLite migrations project).
  - **Postgres:** a generated `tsvector` column + GIN index; query with
    `websearch_to_tsquery`, snippet via `ts_headline`. Added in the Postgres migration.
  - **SQL Server:** two options — (a) SQL Server Full-Text Search (`CONTAINS`), which
    requires the Full-Text feature installed, or (b) a portable `LIKE`-based fallback
    provider (works everywhere, no snippet ranking). Recommended default: the **LIKE
    fallback**, with FTS as an optional enhancement.
- Register the correct `ISceneSearchProvider` in DI based on the active provider.

## Phase 5 — Provider-aware backup
- Refactor `DatabaseBackupService`: extract an `IDatabaseBackupStrategy`. Keep the SQLite
  online-backup as `SqliteBackupStrategy`. For Postgres/SQL Server, either no-op with a
  logged warning ("use native backup tooling") or shell out to `pg_dump` /
  `BACKUP DATABASE` (optional, config-gated). Recommended first pass:
  no-op-with-warning to keep scope contained.

## Phase 6 — Verification
- Build; run `dotnet ef database update` against each provider (SQLite file, a local
  Postgres, a local SQL Server / LocalDB).
- Smoke-test: create book -> chapter -> scene, run a search, trigger a backup, on each
  provider.
- Update `README.md` with the provider switch instructions and per-provider `dotnet ef`
  commands.

## Key risks / call-outs
- **Search is the largest chunk** — SQLite FTS features don't port directly; decide
  whether SQL Server gets true FTS or the LIKE fallback.
- **Three migration histories** to maintain going forward (every model change needs
  `migrations add` run three times).
- Postgres folds unquoted identifiers to lower-case; Npgsql handles this, but verify the
  raw `tsvector`/`ts_headline` SQL uses correctly-quoted `"Scenes"`/`"Title"` column
  names.

## Open questions
- SQL Server search route: native Full-Text (`CONTAINS`) or the portable LIKE fallback?
- Single shared connection-string key resolved by provider, or one key per provider?
