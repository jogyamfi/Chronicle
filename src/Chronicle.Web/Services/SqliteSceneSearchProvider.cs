using System.Data;
using Chronicle.Web.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Services;

/// <summary>SQLite scene search backed by the FTS5 virtual table <c>fts_scenes</c>.</summary>
public class SqliteSceneSearchProvider : ISceneSearchProvider
{
    private const int MaxResults = 100;
    private readonly AppDbContext _db;

    public SqliteSceneSearchProvider(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<SceneSearchResult>> SearchScenesAsync(
        int bookId, string rawQuery, IReadOnlyList<string> tokens)
    {
        var results = new List<SceneSearchResult>();
        if (tokens.Count == 0)
        {
            return results;
        }

        // Safe prefix-AND query: each token becomes a quoted prefix term.
        var matchQuery = string.Join(" ", tokens.Select(t => $"\"{t}\"*"));

        var connection = (SqliteConnection)_db.Database.GetDbConnection();
        var wasClosed = connection.State != ConnectionState.Open;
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
            command.Parameters.AddWithValue("$limit", MaxResults);

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var sceneId = reader.GetInt32(0);
                var sceneTitle = reader.GetString(1);
                var chapterId = reader.GetInt32(2);
                var chapterTitle = reader.GetString(3);
                var snippet = reader.IsDBNull(4) ? string.Empty : reader.GetString(4);
                results.Add(new SceneSearchResult(
                    sceneId, SearchText.HighlightTerms(sceneTitle, tokens),
                    chapterId, chapterTitle, SearchText.MarkersToHtml(snippet)));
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
}
