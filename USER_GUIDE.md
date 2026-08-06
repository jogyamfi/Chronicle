# Chronicle — User Guide

Chronicle is a local, single-user app for writing and organizing novels and long-form fiction. This guide explains what the site can do and how to use it day to day. For installation, configuration, and backups, see [README.md](README.md).

---

## Getting started

1. Start the app and open it in your browser (default <http://localhost:5000>).
2. On first run you'll land on the **Dashboard**. Create your first **Book** to begin.
3. Open the Book, add **Chapters** (and optionally **Parts**), add **Scenes**, and start writing.

### How the site is organized

- **Top navbar** — app logo, the current Book (with a dropdown to switch Books), a global search box, and the **Elements** menu (Characters, Locations, Plot Threads, Tags, Timeline, Statistics, Export).
- **Binder (left)** — a collapsible outline tree of your Parts, Chapters, and Scenes.
- **Main area** — changes with context: the writing editor, an overview page, or a list.
- **Right panel** — metadata for the current Scene (status, POV, tags, linked characters/locations/threads, notes, word-count target).

Your manuscript follows this hierarchy:

```
Book
 └─ Part        (optional — Chapters can sit directly under a Book)
     └─ Chapter
         └─ Scene   (the actual prose you write, in Markdown)
```

---

## Books

The **Dashboard** lists every Book with a word-count progress bar and last-modified date.

- **Create a Book** — click *New Book*, then set the title, subtitle, description, genre, an optional cover image, and an optional overall word-count target.
- **Edit / Delete** — update settings any time; deleting asks for confirmation.
- **Switch Books** — use the Book dropdown in the navbar. The active Book is remembered between visits.

---

## The Binder (outline)

The Binder on the left is how you navigate and structure your manuscript.

- **Add items** — use the quick-add buttons to create a Part, Chapter, or Scene at the right level.
- **Reorder** — drag and drop items within the same parent to change their order.
- **Status at a glance** — each item shows a color-coded status badge (Draft, In Progress, Complete, Needs Revision).
- **Open items** — click a **Scene** to open the editor; click a **Chapter** or **Part** to open its overview page.

---

## Writing scenes

Clicking a Scene opens the full-page Markdown editor with live preview.

- **Write in Markdown** — headings, emphasis, lists, and block quotes are supported and render on export.
- **Live word count** — updates as you type; if you set a target, a progress bar shows how close you are.
- **Auto-save** — your work saves automatically in the background every 30 seconds, without interrupting typing. Each save also logs a writing session used for your statistics.
- **Synopsis (index card)** — a short summary field, separate from the prose body, for outlining at a glance.
- **Right panel metadata** — set the Scene's **status**, **POV**, **word-count target**, **tags**, linked **characters**, **locations**, and **plot threads**, and add **notes**.
- **Snapshots** — click *Save Snapshot* (optionally with a label) to capture a revision you can return to later. See [Revision history](#revision-history-snapshots).

---

## Part & Chapter overviews

Clicking a Part or Chapter opens an overview page that acts as a working outline:

- Edit the **synopsis** in Markdown.
- See a table of child items with their status, word count, and a synopsis preview.
- View the **aggregate word count** for that Part or Chapter.

---

## Characters

Open **Elements → Characters**.

- Keep a searchable list of characters, filterable by role (Protagonist, Antagonist, Supporting, Minor).
- Each **profile** has Markdown fields for a description/bio and a character-arc section, plus aliases.
- A **Scene appearances** list shows every Scene the character is linked to.
- Link characters to Scenes from the Scene editor's right panel.

---

## Locations

Open **Elements → Locations**.

- Maintain a searchable list of places/settings.
- Each **profile** has a Markdown description and an optional image.
- A **Scene appearances** list shows where each location is used.

---

## Plot threads

Open **Elements → Plot Threads**.

- Create named narrative strands (main plot, subplots, character arcs), each with a description and a color for visual coding.
- Link threads to Scenes from the Scene editor.
- Open a thread's **overview** to see every Scene on that thread, listed in story order.

---

## Timeline

Open **Elements → Timeline**.

- Record story events with a flexible chronological date (e.g., "Day 3", "Year 2, Month 5", or an ISO date) and a description.
- Optionally link each event to a Scene, Character, or Location.
- Events display on a visual timeline and can be manually ordered.

---

## Tags & search

- **Tags** — apply freeform, color-coded labels to Scenes, Chapters, Characters, and Locations. Manage them under **Elements → Tags**, and click any tag to browse everything it's applied to.
- **Global search** — use the navbar search box to run a full-text search across Scene content and synopses, character names, and notes. Matches are highlighted in the results.
- **Structured filters** — the search page also lets you filter Scenes by tag, status, or plot thread.

---

## Notes & annotations

- A **Notes** panel is available on Scenes (and other entities) via the right panel.
- Each note is a short, timestamped Markdown snippet.
- Notes are listed by date and can be deleted individually.

---

## Revision history (snapshots)

Every Scene keeps a revision history you control.

- **Save** — capture the current content as a snapshot, with an optional label like "Before major edit."
- **View** — open any snapshot in a read-only Markdown preview.
- **Diff** — compare a snapshot against the current content in a side-by-side diff.
- **Restore** — roll a Scene back to a snapshot. Restoring automatically saves a "before restore" snapshot first, so nothing is lost.

Reach snapshots from the **History** link in the Scene editor header.

---

## Writing goals & statistics

- **Dashboard widgets** — total words versus your Book target, today's word count, and your daily writing streak.
- **Targets** — set word-count targets at the Book, Chapter, and Scene levels; progress bars show how you're tracking.
- **Statistics page** (**Elements → Statistics**) — a words-per-day chart plus per-chapter progress, built from the writing sessions logged on each save.

---

## Exporting your manuscript

Open **Elements → Export**.

1. **Choose a scope** — the whole Book, a single Part, or a single Chapter.
2. **Choose a format** — PDF, EPUB, DOCX, or Markdown (a zip of scene files).
3. **Set options** — include or exclude synopses and notes, and pick a heading style (chapter-and-scene or chapter-only).
4. Click export to download the file.

Under the hood, Scene Markdown is converted to each target format so your formatting carries through.

---

## Tips

- Everything is stored locally — no account or internet is needed, and nothing leaves your machine.
- Set a Book word-count target early to unlock progress bars and streak tracking.
- Use snapshots before large rewrites so you can always compare or roll back.
- Lean on tags and plot threads to slice your manuscript by theme, POV, or storyline.
