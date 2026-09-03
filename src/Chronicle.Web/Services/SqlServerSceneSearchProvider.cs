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
    private readonly ICurrentWorkspaceAccessor _workspaceAccessor;

    public SqlServerSceneSearchProvider(AppDbContext db, ICurrentWorkspaceAccessor workspaceAccessor)
    {
        _db = db;
        _workspaceAccessor = workspaceAccessor;
    }

    public async Task<IReadOnlyList<SceneSearchResult>> SearchScenesAsync(
        int bookId, string rawQuery, IReadOnlyList<string> tokens)
    {
        if (tokens.Count == 0)
        {
            return Array.Empty<SceneSearchResult>();
        }

        // Uses AppDbContext, so the global query filter already scopes this; WorkspaceId is checked
        // again explicitly for defense in depth and consistency with the other two providers.
        var workspaceId = _workspaceAccessor.WorkspaceId ?? -1;

        var like = $"%{SearchText.EscapeLike(rawQuery)}%";
        var rows = await _db.Scenes
            .Where(s => s.Chapter.BookId == bookId && s.WorkspaceId == workspaceId &&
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
