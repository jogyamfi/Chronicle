using Chronicle.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Services;

/// <summary>
/// Portable SQL Server scene search using LIKE across Title/Synopsis/Content. No ranking or
/// server-side snippets, so it works on any SQL Server edition without the Full-Text feature.
/// </summary>
public class SqlServerSceneSearchProvider : ISceneSearchProvider
{
    private const int MaxResults = 100;
    private readonly AppDbContext _db;

    public SqlServerSceneSearchProvider(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<SceneSearchResult>> SearchScenesAsync(
        int bookId, string rawQuery, IReadOnlyList<string> tokens)
    {
        if (tokens.Count == 0)
        {
            return Array.Empty<SceneSearchResult>();
        }

        var like = $"%{SearchText.EscapeLike(rawQuery)}%";
        var rows = await _db.Scenes
            .Where(s => s.Chapter.BookId == bookId &&
                (EF.Functions.Like(s.Title, like, "\\") ||
                 (s.Synopsis != null && EF.Functions.Like(s.Synopsis, like, "\\")) ||
                 (s.Content != null && EF.Functions.Like(s.Content, like, "\\"))))
            .OrderBy(s => s.Chapter.SortOrder).ThenBy(s => s.SortOrder)
            .Take(MaxResults)
            .Select(s => new
            {
                s.Id,
                s.Title,
                ChapterId = s.Chapter.Id,
                ChapterTitle = s.Chapter.Title,
                s.Content
            })
            .ToListAsync();

        return rows
            .Select(s => new SceneSearchResult(
                s.Id,
                SearchText.HighlightTerms(s.Title, tokens),
                s.ChapterId,
                s.ChapterTitle,
                SearchText.MakeSnippetHtml(s.Content ?? string.Empty, rawQuery)))
            .ToList();
    }
}
