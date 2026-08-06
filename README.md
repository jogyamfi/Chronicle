# Chronicle

Chronicle is a single-user, local-first web application for writing and organizing novels and long-form fiction. It provides a binder-style manuscript structure (Books → Parts → Chapters → Scenes), a distraction-friendly Markdown editor with auto-save, rich metadata (characters, locations, plot threads, tags, notes, timeline), full-text search, revision snapshots, writing statistics, and manuscript export to PDF, EPUB, DOCX, and Markdown.

It runs entirely on your machine against a local SQLite database — no accounts, no cloud, no internet required at runtime.

> New to Chronicle? See the [User Guide](USER_GUIDE.md) for a walkthrough of the features and how to use the site.

## Tech stack

- ASP.NET Core 8 Razor Pages (single-user, no authentication)
- SQLite via EF Core 8 (code-first migrations)
- Markdig (Markdown rendering), EasyMDE (editor)
- HTMX for partial updates and auto-save
- SQLite FTS5 for full-text search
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
# 1. Create / update the local database
dotnet ef database update --project src/Chronicle.Web

# 2. Run the app
dotnet run --project src/Chronicle.Web
```

By default the app listens on:

- HTTP: <http://localhost:5000>
- HTTPS: <https://localhost:7132>

Open the site in your browser, create a Book, and start writing.

## Configuration

Settings live in [`src/Chronicle.Web/appsettings.json`](src/Chronicle.Web/appsettings.json) and can be overridden per-environment (e.g. `appsettings.Development.json`), by environment variables, or by command-line arguments.

### Database path

The SQLite file location is controlled by the `Chronicle` connection string:

```json
{
  "ConnectionStrings": {
    "Chronicle": "Data Source=chronicle.db"
  }
}
```

Change `Data Source` to any relative (to the app content root) or absolute path, for example:

```json
"Chronicle": "Data Source=C:\\Users\\me\\Documents\\Chronicle\\chronicle.db"
```

### Port

Set the listening URL(s) when running:

```powershell
dotnet run --project src/Chronicle.Web --urls "http://localhost:8080"
```

Or edit the profiles in [`src/Chronicle.Web/Properties/launchSettings.json`](src/Chronicle.Web/Properties/launchSettings.json).

### Backups

Chronicle automatically snapshots the SQLite database (using SQLite's online-backup API) to a timestamped file on **application start** and **graceful shutdown**. Configure this under the `Backup` section:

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

Backup files are named `chronicle-YYYYMMDD-HHMMSS-<trigger>.db`. To restore, stop the app and copy the desired backup over your active database file (the path from the `Chronicle` connection string).

> Tip: For extra safety, periodically copy the database file (and the `backups` folder) to external storage.

## Project structure

```
Chronicle.sln
documentation/          Implementation plan and product prompt
src/Chronicle.Web/
  Data/                 AppDbContext + EF Core migrations
  Models/               Entity classes
  Pages/                Razor Pages (Books, Binder, Scenes, Search, Export, ...)
  Services/             Domain services (search, snapshots, stats, export, backups, ...)
  TagHelpers/           Markdown tag helper
  ViewComponents/       Binder, notes, tag editor, scene links
  wwwroot/              Static assets (css, js, client libraries, uploads)
```

## Data & privacy

All content is stored locally in the SQLite database and the `wwwroot/uploads` folder (cover images). Nothing is sent off your machine.
