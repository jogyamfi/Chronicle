using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Microsoft.Data.Sqlite;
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

/// <summary>Full-text search over Scenes (FTS5) plus Character names and Notes, scoped to a Book.</summary>
public interface ISearchService
{
    Task<SearchResults> SearchAsync(int bookId, string? query);
}

public class SearchService : ISearchService
{
    private const int MaxResultsPerCategory = 100;

    // Markers wrap FTS matches; they are control characters that never occur in user text,
    // so we can HTML-encode the surrounding snippet safely and then swap them for <mark> tags.
    private const char MatchStart = '\u0002';
    private const char MatchEnd = '\u0003';

    private readonly AppDbContext _db;

    public SearchService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<SearchResults> SearchAsync(int bookId, string? query)
    {
        var trimmed = (query ?? string.Empty).Trim();
        var tokens = Tokenize(trimmed);
        if (tokens.Count == 0)
        {
            return SearchResults.Empty(trimmed);
        }

        var matchQuery = string.Join(" ", tokens.Select(t => $"\"{t}\"*"));
        var scenes = await SearchScenesAsync(bookId, matchQuery, tokens);
        var characters = await SearchCharactersAsync(bookId, trimmed);
        var notes = await SearchNotesAsync(bookId, trimmed);

        return new SearchResults(trimmed, scenes, characters, notes);
    }

    private async Task<IReadOnlyList<SceneSearchResult>> SearchScenesAsync(int bookId, string matchQuery, IReadOnlyList<string> tokens)
    {
        var results = new List<SceneSearchResult>();
        var connection = (SqliteConnection)_db.Database.GetDbConnection();
        var wasClosed = connection.State != System.Data.ConnectionState.Open;
        if (wasClosed)
        {
            await connection.OpenAsync();
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = @"
SELECT s.Id, s.Title, c.Id AS ChapterId, c.Title AS ChapterTitle,
       snippet(fts_scenes, 2, char(2), char(3), '…', 12) AS Snip
FROM fts_scenes
JOIN Scenes s ON s.Id = fts_scenes.rowid
JOIN Chapters c ON c.Id = s.ChapterId
WHERE fts_scenes MATCH $q AND c.BookId = $bookId
ORDER BY fts_scenes.rank
LIMIT $limit;";
            command.Parameters.AddWithValue("$q", matchQuery);
            command.Parameters.AddWithValue("$bookId", bookId);
            command.Parameters.AddWithValue("$limit", MaxResultsPerCategory);

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var sceneId = reader.GetInt32(0);
                var sceneTitle = reader.GetString(1);
                var chapterId = reader.GetInt32(2);
                var chapterTitle = reader.GetString(3);
                var snippet = reader.IsDBNull(4) ? string.Empty : reader.GetString(4);
                results.Add(new SceneSearchResult(
                    sceneId, HighlightTerms(sceneTitle, tokens), chapterId, chapterTitle, HighlightToHtml(snippet)));
            }
        }
        finally
        {
            if (wasClosed)
            {
                await connection.CloseAsync();
            }
        }

        return results;
    }

    private async Task<IReadOnlyList<CharacterSearchResult>> SearchCharactersAsync(int bookId, string term)
    {
        var like = $"%{EscapeLike(term)}%";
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
        var like = $"%{EscapeLike(term)}%";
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

            results.Add(new NoteSearchResult(note.EntityType, note.EntityId, label, MakeSnippetHtml(note.Content!, term)));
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

    /// <summary>Splits free text into a bounded list of alphanumeric search tokens.</summary>
    private static IReadOnlyList<string> Tokenize(string raw) =>
        Regex.Matches(raw, "[\\p{L}\\p{N}]+")
            .Select(m => m.Value)
            .Where(t => t.Length > 0)
            .Take(10)
            .ToList();

    /// <summary>HTML-encodes text and wraps any token (prefix) matches in &lt;mark&gt; tags.</summary>
    private static string HighlightTerms(string text, IReadOnlyList<string> tokens)
    {
        if (tokens.Count == 0 || string.IsNullOrEmpty(text))
        {
            return WebUtility.HtmlEncode(text);
        }

        var pattern = string.Join("|", tokens.Select(Regex.Escape));
        var marked = Regex.Replace(text, pattern, m => $"{MatchStart}{m.Value}{MatchEnd}", RegexOptions.IgnoreCase);
        return WebUtility.HtmlEncode(marked)
            .Replace(MatchStart.ToString(), "<mark>")
            .Replace(MatchEnd.ToString(), "</mark>");
    }

    /// <summary>HTML-encodes an FTS snippet while preserving match markers as &lt;mark&gt; tags.</summary>
    private static string HighlightToHtml(string snippet)
    {
        var encoded = WebUtility.HtmlEncode(snippet);
        return encoded.Replace(MatchStart.ToString(), "<mark>").Replace(MatchEnd.ToString(), "</mark>");
    }

    /// <summary>Builds a highlighted, HTML-safe snippet around the first match in arbitrary text.</summary>
    private static string MakeSnippetHtml(string text, string term)
    {
        const int radius = 60;
        var index = text.IndexOf(term, StringComparison.OrdinalIgnoreCase);
        int start = 0, matchLength = 0;
        if (index >= 0)
        {
            start = Math.Max(0, index - radius);
            matchLength = term.Length;
        }

        var end = index >= 0
            ? Math.Min(text.Length, index + matchLength + radius)
            : Math.Min(text.Length, radius * 2);

        var builder = new StringBuilder();
        if (start > 0)
        {
            builder.Append("…");
        }

        builder.Append(WebUtility.HtmlEncode(text[start..(index >= 0 ? index : end)]));
        if (index >= 0)
        {
            builder.Append("<mark>").Append(WebUtility.HtmlEncode(text.Substring(index, matchLength))).Append("</mark>");
            builder.Append(WebUtility.HtmlEncode(text[(index + matchLength)..end]));
        }

        if (end < text.Length)
        {
            builder.Append("…");
        }

        return builder.ToString();
    }

    private static string EscapeLike(string term) =>
        term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
