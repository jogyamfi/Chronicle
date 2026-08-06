using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Services;

public interface IExportService
{
    Task<ExportResult?> ExportAsync(ExportRequest request);
}

public class ExportService : IExportService
{
    private readonly AppDbContext _db;

    public ExportService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ExportResult?> ExportAsync(ExportRequest request)
    {
        var manuscript = await BuildManuscriptAsync(request);
        if (manuscript is null)
        {
            return null;
        }

        var baseName = Sanitize(manuscript.Title);
        return request.Format switch
        {
            ExportFormat.Markdown => new ExportResult(
                MarkdownZipRenderer.Render(manuscript, request),
                "application/zip",
                $"{baseName}.zip"),
            ExportFormat.Docx => new ExportResult(
                DocxRenderer.Render(manuscript, request),
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                $"{baseName}.docx"),
            ExportFormat.Pdf => new ExportResult(
                PdfRenderer.Render(manuscript, request),
                "application/pdf",
                $"{baseName}.pdf"),
            ExportFormat.Epub => new ExportResult(
                EpubRenderer.Render(manuscript, request),
                "application/epub+zip",
                $"{baseName}.epub"),
            _ => null
        };
    }

    private async Task<ExportManuscript?> BuildManuscriptAsync(ExportRequest request)
    {
        var book = await _db.Books.AsNoTracking()
            .Where(b => b.Id == request.BookId)
            .Select(b => new { b.Id, b.Title, b.Subtitle })
            .FirstOrDefaultAsync();
        if (book is null)
        {
            return null;
        }

        // Resolve which chapters to include, in reading order.
        var ordered = await StoryOrder.ForBookAsync(_db, book.Id);
        var chapterIds = ordered.Select(s => s.ChapterId).Distinct().ToList();

        var chapters = await _db.Chapters.AsNoTracking()
            .Where(c => c.BookId == book.Id)
            .Select(c => new { c.Id, c.PartId, c.Title, c.Synopsis })
            .ToListAsync();
        var chapterById = chapters.ToDictionary(c => c.Id);

        // Chapter order = distinct chapter ids as they first appear in reading order.
        var orderedChapterIds = new List<int>();
        foreach (var id in chapterIds)
        {
            if (!orderedChapterIds.Contains(id))
            {
                orderedChapterIds.Add(id);
            }
        }

        // Apply scope filter.
        string manuscriptTitle = book.Title;
        switch (request.Scope)
        {
            case ExportScope.Part when request.TargetId is int partId:
                orderedChapterIds = orderedChapterIds
                    .Where(id => chapterById.TryGetValue(id, out var c) && c.PartId == partId)
                    .ToList();
                var partTitle = await _db.Parts.AsNoTracking()
                    .Where(p => p.Id == partId).Select(p => p.Title).FirstOrDefaultAsync();
                if (!string.IsNullOrWhiteSpace(partTitle))
                {
                    manuscriptTitle = $"{book.Title} — {partTitle}";
                }
                break;

            case ExportScope.Chapter when request.TargetId is int chapterId:
                orderedChapterIds = orderedChapterIds.Where(id => id == chapterId).ToList();
                if (chapterById.TryGetValue(chapterId, out var ch))
                {
                    manuscriptTitle = $"{book.Title} — {ch.Title}";
                }
                break;
        }

        // Scenes grouped by chapter, in reading order.
        var scenesByChapter = ordered
            .GroupBy(s => s.ChapterId)
            .ToDictionary(g => g.Key, g => g.OrderBy(s => s.Index).Select(s => s.SceneId).ToList());

        var neededSceneIds = orderedChapterIds
            .SelectMany(id => scenesByChapter.TryGetValue(id, out var list) ? list : new List<int>())
            .ToList();

        var sceneData = await _db.Scenes.AsNoTracking()
            .Where(s => neededSceneIds.Contains(s.Id))
            .Select(s => new { s.Id, s.Title, s.Synopsis, s.Content })
            .ToListAsync();
        var sceneById = sceneData.ToDictionary(s => s.Id);

        // Notes (polymorphic) only when requested.
        Dictionary<int, List<string>> chapterNotes = new();
        Dictionary<int, List<string>> sceneNotes = new();
        if (request.IncludeNotes)
        {
            var chNoteList = await _db.Notes.AsNoTracking()
                .Where(n => n.EntityType == NoteEntityType.Chapter && orderedChapterIds.Contains(n.EntityId))
                .Select(n => new { n.EntityId, n.Content })
                .ToListAsync();
            chapterNotes = chNoteList
                .Where(n => !string.IsNullOrWhiteSpace(n.Content))
                .GroupBy(n => n.EntityId)
                .ToDictionary(g => g.Key, g => g.Select(n => n.Content!).ToList());

            var scNoteList = await _db.Notes.AsNoTracking()
                .Where(n => n.EntityType == NoteEntityType.Scene && neededSceneIds.Contains(n.EntityId))
                .Select(n => new { n.EntityId, n.Content })
                .ToListAsync();
            sceneNotes = scNoteList
                .Where(n => !string.IsNullOrWhiteSpace(n.Content))
                .GroupBy(n => n.EntityId)
                .ToDictionary(g => g.Key, g => g.Select(n => n.Content!).ToList());
        }

        var exportChapters = new List<ExportChapter>();
        foreach (var chapterId in orderedChapterIds)
        {
            if (!chapterById.TryGetValue(chapterId, out var chapter))
            {
                continue;
            }

            var scenes = new List<ExportScene>();
            if (scenesByChapter.TryGetValue(chapterId, out var sceneIds))
            {
                foreach (var sceneId in sceneIds)
                {
                    if (!sceneById.TryGetValue(sceneId, out var scene))
                    {
                        continue;
                    }

                    scenes.Add(new ExportScene(
                        scene.Id,
                        scene.Title,
                        scene.Synopsis,
                        scene.Content ?? string.Empty,
                        sceneNotes.TryGetValue(sceneId, out var sn) ? sn : Array.Empty<string>()));
                }
            }

            exportChapters.Add(new ExportChapter(
                chapter.Id,
                chapter.Title,
                chapter.Synopsis,
                chapterNotes.TryGetValue(chapterId, out var cn) ? cn : Array.Empty<string>(),
                scenes));
        }

        return new ExportManuscript(manuscriptTitle, book.Subtitle, exportChapters);
    }

    internal static string Sanitize(string name)
    {
        var cleaned = new string(name.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' or ' ' ? c : '-').ToArray());
        cleaned = cleaned.Trim().Replace(' ', '-');
        while (cleaned.Contains("--"))
        {
            cleaned = cleaned.Replace("--", "-");
        }

        return string.IsNullOrWhiteSpace(cleaned) ? "manuscript" : cleaned;
    }
}
