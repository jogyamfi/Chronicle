using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Services;

public record SceneSearchResult(int SceneId, string SceneTitleHtml, int ChapterId, string ChapterTitle, string SnippetHtml)
{
    public bool HasSnippet => !string.IsNullOrWhiteSpace(SnippetHtml);
}

public record CharacterSearchResult(int CharacterId, string Name, string RoleLabel);

public record NoteSearchResult(NoteEntityType EntityType, int EntityId, string EntityLabel, string SnippetHtml);

public record SearchResults(
    string Query,
    IReadOnlyList<SceneSearchResult> Scenes,
    IReadOnlyList<CharacterSearchResult> Characters,
    IReadOnlyList<NoteSearchResult> Notes)
{
    public int TotalCount => Scenes.Count + Characters.Count + Notes.Count;
    public static SearchResults Empty(string query) =>
        new(query, Array.Empty<SceneSearchResult>(), Array.Empty<CharacterSearchResult>(), Array.Empty<NoteSearchResult>());
}

/// <summary>Search over Scenes (via the active provider's <see cref="ISceneSearchProvider"/>) plus Character names and Notes, scoped to a Book.</summary>
public interface ISearchService
{
    Task<SearchResults> SearchAsync(int bookId, string? query);
}

public class SearchService : ISearchService
{
    private const int MaxResultsPerCategory = 100;

    private readonly AppDbContext _db;
    private readonly ISceneSearchProvider _sceneSearch;

    public SearchService(AppDbContext db, ISceneSearchProvider sceneSearch)
    {
        _db = db;
        _sceneSearch = sceneSearch;
    }

    public async Task<SearchResults> SearchAsync(int bookId, string? query)
    {
        var trimmed = (query ?? string.Empty).Trim();
        var tokens = SearchText.Tokenize(trimmed);
        if (tokens.Count == 0)
        {
            return SearchResults.Empty(trimmed);
        }

        var scenes = await _sceneSearch.SearchScenesAsync(bookId, trimmed, tokens);
        var characters = await SearchCharactersAsync(bookId, trimmed);
        var notes = await SearchNotesAsync(bookId, trimmed);

        return new SearchResults(trimmed, scenes, characters, notes);
    }

    private async Task<IReadOnlyList<CharacterSearchResult>> SearchCharactersAsync(int bookId, string term)
    {
        var like = $"%{SearchText.EscapeLike(term)}%";
        var rows = await _db.Characters
            .Where(c => c.BookId == bookId &&
                (EF.Functions.Like(c.Name, like, "\\") ||
                 (c.Aliases != null && EF.Functions.Like(c.Aliases, like, "\\"))))
            .OrderBy(c => c.Name)
            .Take(MaxResultsPerCategory)
            .Select(c => new { c.Id, c.Name, c.Role })
            .ToListAsync();

        return rows
            .Select(c => new CharacterSearchResult(c.Id, c.Name, c.Role.ToString()))
            .ToList();
    }

    private async Task<IReadOnlyList<NoteSearchResult>> SearchNotesAsync(int bookId, string term)
    {
        var like = $"%{SearchText.EscapeLike(term)}%";
        var matches = await _db.Notes
            .Where(n => n.Content != null && EF.Functions.Like(n.Content, like, "\\"))
            .OrderByDescending(n => n.UpdatedAt)
            .Select(n => new { n.EntityType, n.EntityId, n.Content })
            .ToListAsync();

        if (matches.Count == 0)
        {
            return Array.Empty<NoteSearchResult>();
        }

        // Resolve which notes belong to the current Book and build a human-readable label per entity.
        var labels = await ResolveNoteEntityLabelsAsync(bookId, matches.Select(m => (m.EntityType, m.EntityId)));

        var results = new List<NoteSearchResult>();
        foreach (var note in matches)
        {
            if (!labels.TryGetValue((note.EntityType, note.EntityId), out var label))
            {
                continue;
            }

            results.Add(new NoteSearchResult(note.EntityType, note.EntityId, label, SearchText.MakeSnippetHtml(note.Content!, term)));
            if (results.Count >= MaxResultsPerCategory)
            {
                break;
            }
        }

        return results;
    }

    private async Task<Dictionary<(NoteEntityType, int), string>> ResolveNoteEntityLabelsAsync(
        int bookId, IEnumerable<(NoteEntityType Type, int Id)> refs)
    {
        var byType = refs.Distinct().GroupBy(r => r.Type).ToDictionary(g => g.Key, g => g.Select(r => r.Id).ToList());
        var labels = new Dictionary<(NoteEntityType, int), string>();

        foreach (var (type, ids) in byType)
        {
            switch (type)
            {
                case NoteEntityType.Book:
                    foreach (var id in ids.Where(id => id == bookId))
                    {
                        labels[(type, id)] = "Book";
                    }
                    break;

                case NoteEntityType.Part:
                    foreach (var p in await _db.Parts.Where(p => p.BookId == bookId && ids.Contains(p.Id))
                                 .Select(p => new { p.Id, p.Title }).ToListAsync())
                    {
                        labels[(type, p.Id)] = $"Part · {p.Title}";
                    }
                    break;

                case NoteEntityType.Chapter:
                    foreach (var c in await _db.Chapters.Where(c => c.BookId == bookId && ids.Contains(c.Id))
                                 .Select(c => new { c.Id, c.Title }).ToListAsync())
                    {
                        labels[(type, c.Id)] = $"Chapter · {c.Title}";
                    }
                    break;

                case NoteEntityType.Scene:
                    foreach (var s in await _db.Scenes.Where(s => s.Chapter.BookId == bookId && ids.Contains(s.Id))
                                 .Select(s => new { s.Id, s.Title }).ToListAsync())
                    {
                        labels[(type, s.Id)] = $"Scene · {s.Title}";
                    }
                    break;

                case NoteEntityType.Character:
                    foreach (var c in await _db.Characters.Where(c => c.BookId == bookId && ids.Contains(c.Id))
                                 .Select(c => new { c.Id, c.Name }).ToListAsync())
                    {
                        labels[(type, c.Id)] = $"Character · {c.Name}";
                    }
                    break;

                case NoteEntityType.Location:
                    foreach (var l in await _db.Locations.Where(l => l.BookId == bookId && ids.Contains(l.Id))
                                 .Select(l => new { l.Id, l.Name }).ToListAsync())
                    {
                        labels[(type, l.Id)] = $"Location · {l.Name}";
                    }
                    break;
            }
        }

        return labels;
    }
}
