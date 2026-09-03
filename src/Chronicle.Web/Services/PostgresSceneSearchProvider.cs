using System.Data;
using Chronicle.Web.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Chronicle.Web.Services;

/// <summary>
/// PostgreSQL scene search over the generated <c>SearchVector</c> tsvector column
/// (created by the Postgres <c>AddSceneSearchVector</c> migration), ranked with
/// <c>ts_rank</c> and snippetted with <c>ts_headline</c>.
/// </summary>
public class PostgresSceneSearchProvider : ISceneSearchProvider
{
    private const int MaxResults = 100;
    private readonly AppDbContext _db;
    private readonly ICurrentWorkspaceAccessor _workspaceAccessor;

    public PostgresSceneSearchProvider(AppDbContext db, ICurrentWorkspaceAccessor workspaceAccessor)
    {
        _db = db;
        _workspaceAccessor = workspaceAccessor;
    }

    public async Task<IReadOnlyList<SceneSearchResult>> SearchScenesAsync(
        int bookId, string rawQuery, IReadOnlyList<string> tokens)
    {
        var results = new List<SceneSearchResult>();
        if (tokens.Count == 0)
        {
            return results;
        }

        var headlineOptions =
            $"StartSel={SearchText.MatchStart},StopSel={SearchText.MatchEnd}," +
            "MaxWords=18,MinWords=6,ShortWord=2,HighlightAll=FALSE";

        // This queries the base tables directly (bypassing AppDbContext's global query filter), so
        // WorkspaceId must be enforced explicitly here; -1 fails closed when there is no active workspace.
        var workspaceId = _workspaceAccessor.WorkspaceId ?? -1;

        var connection = (NpgsqlConnection)_db.Database.GetDbConnection();
        var wasClosed = connection.State != ConnectionState.Open;
        if (wasClosed)
        {
            await connection.OpenAsync();
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = @"
SELECT s.""Id"", s.""Title"", c.""Id"" AS ChapterId, c.""Title"" AS ChapterTitle,
       ts_headline('english', coalesce(s.""Content"", ''),
                   websearch_to_tsquery('english', @q), @opts) AS Snip
FROM ""Scenes"" s
JOIN ""Chapters"" c ON c.""Id"" = s.""ChapterId""
WHERE s.""SearchVector"" @@ websearch_to_tsquery('english', @q) AND c.""BookId"" = @bookId AND s.""WorkspaceId"" = @workspaceId
ORDER BY ts_rank(s.""SearchVector"", websearch_to_tsquery('english', @q)) DESC
LIMIT @limit;";
            command.Parameters.AddWithValue("q", rawQuery);
            command.Parameters.AddWithValue("opts", headlineOptions);
            command.Parameters.AddWithValue("bookId", bookId);
            command.Parameters.AddWithValue("workspaceId", workspaceId);
            command.Parameters.AddWithValue("limit", MaxResults);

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
