using Chronicle.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Services;

/// <summary>Computes the reading order of a Book's Scenes (Part → Chapter → Scene sort order).</summary>
public static class StoryOrder
{
    public record OrderedScene(int SceneId, int Index, string SceneTitle, string ChapterTitle, int ChapterId);

    public static async Task<IReadOnlyList<OrderedScene>> ForBookAsync(AppDbContext db, int bookId)
    {
        var parts = await db.Parts
            .Where(p => p.BookId == bookId)
            .OrderBy(p => p.SortOrder)
            .Select(p => new { p.Id, p.SortOrder })
            .ToListAsync();
        var partRank = parts.Select((p, i) => (p.Id, i)).ToDictionary(x => x.Id, x => x.i);

        var chapters = await db.Chapters
            .Where(c => c.BookId == bookId)
            .OrderBy(c => c.SortOrder)
            .Select(c => new { c.Id, c.PartId, c.SortOrder, c.Title })
            .ToListAsync();

        var scenes = await db.Scenes
            .Where(s => s.Chapter.BookId == bookId)
            .OrderBy(s => s.SortOrder)
            .Select(s => new { s.Id, s.ChapterId, s.SortOrder, s.Title })
            .ToListAsync();

        var scenesByChapter = scenes.GroupBy(s => s.ChapterId).ToDictionary(g => g.Key, g => g.OrderBy(s => s.SortOrder).ToList());

        // Chapters ordered by (part rank, chapter sort). Loose chapters (no part) sort after parts.
        var orderedChapters = chapters
            .OrderBy(c => c.PartId is int pid && partRank.TryGetValue(pid, out var r) ? r : int.MaxValue)
            .ThenBy(c => c.SortOrder)
            .ToList();

        var result = new List<OrderedScene>();
        var index = 0;
        foreach (var chapter in orderedChapters)
        {
            if (!scenesByChapter.TryGetValue(chapter.Id, out var chapterScenes))
            {
                continue;
            }

            foreach (var scene in chapterScenes)
            {
                result.Add(new OrderedScene(scene.Id, index++, scene.Title, chapter.Title, chapter.Id));
            }
        }

        return result;
    }
}
