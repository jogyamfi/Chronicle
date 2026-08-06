# Implementation Plan: Chronicle — Novel & Story Authoring Application

> Derived from [prompt.md](prompt.md). This plan breaks delivery into sequential phases. Each phase is independently runnable and testable, and ends with a working, demonstrable increment.

## Confirmed Technical Decisions

| Area | Decision |
|---|---|
| UI stack | ASP.NET Core 8 Razor Pages, single-user, no auth |
| Database | SQLite via EF Core 8 (code-first migrations) |
| Editor | EasyMDE (Markdown, live preview) |
| Server Markdown | Markdig |
| Page interactivity | **HTMX** for binder tree + auto-save (partial updates, minimal JS) |
| Full-text search | SQLite **FTS5** kept in sync via **SQLite triggers** on Scene insert/update/delete |
| Writing statistics | Dedicated **WritingSession** table, logged on each auto-save |
| PDF export | QuestPDF |
| DOCX export | DocumentFormat.OpenXml |
| EPUB export | EpubSharp (or hand-rolled EPUB zip) |
| Diff (snapshots) | DiffPlex |
| CSS | Bootstrap 5 |

---

## Phase Overview

| Phase | Title | Outcome |
|---|---|---|
| 0 | Project Setup & Tooling | Solution builds and runs an empty app |
| 1 | Data Model & Persistence | All entities, DbContext, migrations, seed data |
| 2 | Layout & Navigation Shell | Navbar, sidebar, main/right panels, dark mode |
| 3 | Book Management | Full Book CRUD + dashboard |
| 4 | Binder & Structure (Part/Chapter/Scene) | Hierarchy CRUD + HTMX drag-drop reorder |
| 5 | Scene Editor & Auto-save | EasyMDE editor, live word count, auto-save, WritingSession logging |
| 6 | Metadata & Cross-linking | Tags, Notes, Plot Threads, Characters, Locations, Scene links |
| 7 | Search (FTS5) | Trigger-backed full-text search + tag/status filters |
| 8 | Revision History (Snapshots) | Save, list, view, diff, restore |
| 9 | Timeline & Writing Statistics | Timeline events + words-per-day charts |
| 10 | Export | PDF, EPUB, DOCX, Markdown zip with scope selection |
| 11 | Polish, Hardening & Docs | Validation, error handling, backups, README |

---

## Phase 0 — Project Setup & Tooling

**Goal:** A running ASP.NET Core 8 Razor Pages app with the folder structure and dependencies in place.

Tasks:
1. Create solution `Chronicle.sln` and project `Chronicle.Web` (Razor Pages, .NET 8).
2. Add NuGet packages: `Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.EntityFrameworkCore.Design`, `Markdig`, `DiffPlex`, `QuestPDF`, `DocumentFormat.OpenXml`, `EpubSharp`.
3. Add client libraries (LibMan or CDN): Bootstrap 5, HTMX, EasyMDE, SortableJS, Chart.js.
4. Create folder skeleton: `Pages/`, `Models/`, `Data/`, `Services/`, `TagHelpers/`, `wwwroot/{js,css,uploads}`.
5. Configure `appsettings.json` with configurable SQLite path (`Data Source=chronicle.db`) and port.
6. Confirm app launches on `localhost` with a placeholder home page.

**Exit criteria:** `dotnet run` serves an empty page; all packages restore cleanly.

---

## Phase 1 — Data Model & Persistence

**Goal:** Complete EF Core model matching the prompt, with migrations and seed data.

Tasks:
1. Create a `BaseEntity` (`Id`, `CreatedAt`, `UpdatedAt`) and shared `Status` enum(s).
2. Implement core entities: `Book`, `Part`, `Chapter`, `Scene`.
3. Implement metadata entities: `PlotThread`, `Character`, `Location`, `TimelineEvent`, `Tag`, `Note`, `Snapshot`, `WritingSession`.
4. Implement many-to-many join entities: `PlotThreadScene`, `SceneCharacter`, `SceneLocation`, and tag joins (`SceneTag`, `ChapterTag`, `CharacterTag`, `LocationTag`).
5. Configure relationships, delete behaviors (cascade for children), and indexes in `AppDbContext.OnModelCreating`.
6. Add `UpdatedAt` auto-stamping via `SaveChanges` override.
7. Create initial migration; add seed data (one sample Book with a Part, Chapter, and Scene).

**Exit criteria:** `dotnet ef database update` creates `chronicle.db`; seed data present; model diagram matches the hierarchy.

---

## Phase 2 — Layout & Navigation Shell

**Goal:** The persistent app frame all pages render into.

Tasks:
1. Build `_Layout.cshtml`: top navbar (logo, current-Book dropdown, global search box), collapsible left sidebar (binder placeholder), main content area, collapsible right metadata panel.
2. Add Bootstrap 5 theming + a custom stylesheet.
3. Implement dark-mode toggle persisted in `localStorage`.
4. Wire HTMX at layout level (global `hx-` config, CSRF token header).
5. Create a `MarkdownRenderer` tag helper (Markdig) for rendering Markdown to HTML safely (sanitize output).

**Exit criteria:** Consistent shell renders on every page; dark mode toggles and persists; Markdown tag helper renders sample content.

---

## Phase 3 — Book Management

**Goal:** Create and manage Books; dashboard entry point.

Tasks:
1. Dashboard page (`Pages/Books/Index`): list Books with word-count progress bar and last-modified date.
2. Create / Edit Book pages: title, subtitle, description (EasyMDE), genre, word-count target.
3. Cover image upload to `wwwroot/uploads` (validate type/size).
4. Delete Book with confirmation modal (cascades to children).
5. Current-Book selection persisted (session/cookie) to drive navbar dropdown.

**Exit criteria:** User can create, edit, delete Books and switch the active Book.

---

## Phase 4 — Binder & Structure (Part / Chapter / Scene)

**Goal:** The outline tree and structural CRUD with reordering.

Tasks:
1. Binder partial (`Pages/Binder`): recursive tree of Parts → Chapters → Scenes, collapsible, color-coded status badges.
2. Quick-add buttons at each level (+ Part, + Chapter, + Scene) via HTMX partial swaps.
3. Part CRUD and Chapter CRUD (Chapter may attach to a Part or directly to Book).
4. Scene create/rename/delete (content editing handled in Phase 5).
5. Drag-and-drop reorder within a parent (SortableJS → HTMX/AJAX endpoint updating `SortOrder`).
6. Clicking a node routes to its editor/overview.
7. Part/Chapter overview pages: synopsis editor, child table (status, word count, synopsis preview), aggregate word count.

**Exit criteria:** Full hierarchy can be built, reordered by drag-drop, and navigated from the binder.

---

## Phase 5 — Scene Editor & Auto-save

**Goal:** The core writing surface.

Tasks:
1. Scene editor page: full-page EasyMDE for `Content`, separate synopsis textarea, right-panel metadata (status, POV, word-count target, timeline position).
2. Live word count in status bar; progress bar when a target is set.
3. Auto-save every 30 s via background HTMX/AJAX POST (non-blocking).
4. On each auto-save, log/update a `WritingSession` row (words written that day) — feeds Phase 9 stats.
5. `WordCountService` for consistent counting (server + client parity).
6. "Save Snapshot" button (persists a `Snapshot`; full flow in Phase 8).

**Exit criteria:** Writing in a Scene auto-saves reliably, word count updates live, and writing sessions are recorded.

---

## Phase 6 — Metadata & Cross-linking

**Goal:** Tags, Notes, Plot Threads, Characters, Locations, and their Scene associations.

Tasks:
1. Tag system: per-Book CRUD with color; polymorphic application to Scene/Chapter/Character/Location via join tables.
2. Notes system: polymorphic Notes panel on Book/Part/Chapter/Scene/Character/Location; add/list (chronological)/delete.
3. Plot Thread management (name, color, description); link/unlink Scenes; per-thread Scene list in story order.
4. Character management: list with role filter/search; profile page (Description + Arc via EasyMDE); Scene appearances (reverse lookup).
5. Location management: list/search; profile with Markdown description + optional image upload; Scene appearances.
6. Scene editor panels to link Characters, Locations, and Plot Threads (searchable multi-select).

**Exit criteria:** Scenes can be tagged, annotated, and linked to threads/characters/locations, with reverse lookups working.

---

## Phase 7 — Search (FTS5)

**Goal:** Fast full-text search plus structured filters.

Tasks:
1. Create an FTS5 virtual table (`fts_scenes`) over Scene `Title`, `Synopsis`, `Content` via a raw-SQL migration.
2. Add SQLite triggers (insert/update/delete on Scene) to keep `fts_scenes` in sync automatically.
3. `SearchService`: query FTS5, rank results, snippet highlighting.
4. Global search results page: matches across Scene content/synopsis, character names, and notes.
5. Binder filters: by tag, status, and plot thread.
6. Tag browser: click a tag to list all tagged entities across the Book.

**Exit criteria:** Search returns highlighted results < 500 ms on a large manuscript; index stays correct through edits/deletes.

---

## Phase 8 — Revision History (Snapshots)

**Goal:** Per-Scene version history with diff and restore.

Tasks:
1. `SnapshotService`: create snapshot (copy `Content`, compute word count, optional label).
2. Snapshot list on each Scene (date, label, word count).
3. Read-only Markdown preview of any snapshot.
4. Diff view (DiffPlex) — inline or side-by-side vs. current content.
5. Restore: replace current content, first auto-creating a "before restore" snapshot.

**Exit criteria:** User can snapshot, compare, and safely restore Scene versions.

---

## Phase 9 — Timeline & Writing Statistics

**Goal:** Chronology tracking and progress analytics.

Tasks:
1. Timeline event CRUD; link to Scene/Character/Location; sort by `ChronologicalDate` or manual `SortOrder`.
2. Timeline list view (CSS visual timeline as stretch).
3. Writing statistics page: words-per-day chart (Chart.js) sourced from `WritingSession`.
4. Dashboard widgets: total words vs. target, daily streak; per-Chapter/Scene target bars.

**Exit criteria:** Timeline events manageable and linked; stats page renders accurate daily progress.

---

## Phase 10 — Export

**Goal:** Produce distributable manuscript files.

Tasks:
1. Shared pipeline: Scene Markdown → Markdig HTML → target format.
2. Export scope selection: whole Book / single Part / single Chapter.
3. Export settings: include/exclude synopsis, include/exclude notes, heading styles.
4. `ExportService` implementations: DOCX (OpenXml), PDF (QuestPDF), EPUB (EpubSharp), Markdown (zip of scene files).
5. Export UI page with scope + options and download.

**Exit criteria:** All four formats export correctly for each scope with chosen options.

---

## Phase 11 — Polish, Hardening & Docs

**Goal:** Production-quality single-user app.

Tasks:
1. Input validation and friendly error pages across all forms.
2. Guard file uploads (type/size/path) and sanitize rendered Markdown (XSS).
3. Local backup: automatic copy of `chronicle.db` on app start/close.
4. Empty-state UX and loading indicators (HTMX).
5. Performance pass on large manuscripts (query/indexes).
6. `README.md`: run, configure DB path/port, back up data.

**Exit criteria:** App is robust, safe with local files, documented, and ready for daily use.

---

## Cross-Cutting Concerns (apply every phase)

- **Non-functional targets:** local-only `chronicle.db` (configurable path); no internet at runtime; search < 500 ms; non-blocking auto-save.
- **Testing:** unit tests for `WordCountService`, `SnapshotService`, `SearchService`, `ExportService`; integration tests for CRUD and migrations.
- **Security:** validate all boundaries (uploads, Markdown rendering), anti-forgery on HTMX POSTs.
- **Out of scope (per prompt):** auth/multi-user, cloud sync, real-time collaboration, grammar/spell check, import, mobile-native, AI assistance.

---

## Suggested Milestones

- **MVP (usable writing tool):** Phases 0–5 — create a Book, structure it, and write with auto-save.
- **Full authoring toolkit:** Phases 6–9 — metadata, search, revisions, timeline, stats.
- **Publish-ready:** Phases 10–11 — export and hardening.
