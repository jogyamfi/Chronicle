using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Services;

public interface IBinderService
{
    /// <summary>Builds the binder tree for the supplied Book, or the first Book when none is specified.</summary>
    Task<BinderTree?> BuildTreeForCurrentAsync(int? cookieBookId);

    /// <summary>Builds the binder tree for a specific Book.</summary>
    Task<BinderTree?> BuildTreeAsync(int bookId);
}

public class BinderService : IBinderService
{
    private readonly AppDbContext _db;

    public BinderService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<BinderTree?> BuildTreeForCurrentAsync(int? cookieBookId)
    {
        Book? book = null;
        if (cookieBookId is int id)
        {
            book = await _db.Books.FirstOrDefaultAsync(b => b.Id == id);
        }

        book ??= await _db.Books.OrderBy(b => b.Title).FirstOrDefaultAsync();
        return book is null ? null : await BuildTreeAsync(book.Id, book.Title);
    }

    public async Task<BinderTree?> BuildTreeAsync(int bookId)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == bookId);
        return book is null ? null : await BuildTreeAsync(bookId, book.Title);
    }

    private async Task<BinderTree> BuildTreeAsync(int bookId, string bookTitle)
    {
        var parts = await _db.Parts
            .Where(p => p.BookId == bookId)
            .OrderBy(p => p.SortOrder)
            .Select(p => new { p.Id, p.Title, p.Status })
            .ToListAsync();

        var chapters = await _db.Chapters
            .Where(c => c.BookId == bookId)
            .OrderBy(c => c.SortOrder)
            .Select(c => new { c.Id, c.PartId, c.Title, c.Status })
            .ToListAsync();

        var scenes = await _db.Scenes
            .Where(s => s.Chapter.BookId == bookId)
            .OrderBy(s => s.SortOrder)
            .Select(s => new { s.Id, s.ChapterId, s.Title, s.Status, s.Content })
            .ToListAsync();

        var scenesByChapter = scenes
            .GroupBy(s => s.ChapterId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<BinderScene>)g
                    .Select(s => new BinderScene(s.Id, s.Title, s.Status, WordCountHelper.Count(s.Content)))
                    .ToList());

        BinderChapter MapChapter(int id, string title, WorkStatus status) =>
            new(id, title, status,
                scenesByChapter.TryGetValue(id, out var list) ? list : Array.Empty<BinderScene>());

        var chaptersByPart = chapters
            .Where(c => c.PartId is not null)
            .GroupBy(c => c.PartId!.Value)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<BinderChapter>)g.Select(c => MapChapter(c.Id, c.Title, c.Status)).ToList());

        var looseChapters = chapters
            .Where(c => c.PartId is null)
            .Select(c => MapChapter(c.Id, c.Title, c.Status))
            .ToList();

        var partNodes = parts
            .Select(p => new BinderPart(p.Id, p.Title, p.Status,
                chaptersByPart.TryGetValue(p.Id, out var cl) ? cl : Array.Empty<BinderChapter>()))
            .ToList();

        return new BinderTree(bookId, bookTitle, partNodes, looseChapters);
    }
}

public record BinderTree(
    int BookId,
    string BookTitle,
    IReadOnlyList<BinderPart> Parts,
    IReadOnlyList<BinderChapter> LooseChapters);

public record BinderPart(
    int Id,
    string Title,
    WorkStatus Status,
    IReadOnlyList<BinderChapter> Chapters);

public record BinderChapter(
    int Id,
    string Title,
    WorkStatus Status,
    IReadOnlyList<BinderScene> Scenes);

public record BinderScene(
    int Id,
    string Title,
    SceneStatus Status,
    int WordCount);

/// <summary>Maps status enums to Bootstrap badge classes and human-friendly labels.</summary>
public static class StatusDisplay
{
    public static string BadgeClass(WorkStatus status) => status switch
    {
        WorkStatus.Draft => "text-bg-secondary",
        WorkStatus.InProgress => "text-bg-info",
        WorkStatus.Complete => "text-bg-success",
        _ => "text-bg-secondary",
    };

    public static string Label(WorkStatus status) => status switch
    {
        WorkStatus.InProgress => "In progress",
        _ => status.ToString(),
    };

    public static string BadgeClass(SceneStatus status) => status switch
    {
        SceneStatus.Draft => "text-bg-secondary",
        SceneStatus.InProgress => "text-bg-info",
        SceneStatus.Complete => "text-bg-success",
        SceneStatus.NeedsRevision => "text-bg-warning",
        _ => "text-bg-secondary",
    };

    public static string Label(SceneStatus status) => status switch
    {
        SceneStatus.InProgress => "In progress",
        SceneStatus.NeedsRevision => "Needs revision",
        _ => status.ToString(),
    };
}
