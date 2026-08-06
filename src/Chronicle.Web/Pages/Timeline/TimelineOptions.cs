using Chronicle.Web.Data;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Timeline;

/// <summary>Loads the Scene/Character/Location select lists used by timeline event forms.</summary>
internal static class TimelineOptions
{
    public static async Task<(IReadOnlyList<SelectListItem> Scenes, IReadOnlyList<SelectListItem> Characters, IReadOnlyList<SelectListItem> Locations)>
        LoadAsync(AppDbContext db, int bookId)
    {
        var ordered = await StoryOrder.ForBookAsync(db, bookId);
        var scenes = ordered
            .Select(s => new SelectListItem($"{s.ChapterTitle} — {s.SceneTitle}", s.SceneId.ToString()))
            .ToList();

        var characters = await db.Characters
            .Where(c => c.BookId == bookId)
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem(c.Name, c.Id.ToString()))
            .ToListAsync();

        var locations = await db.Locations
            .Where(l => l.BookId == bookId)
            .OrderBy(l => l.Name)
            .Select(l => new SelectListItem(l.Name, l.Id.ToString()))
            .ToListAsync();

        return (scenes, characters, locations);
    }
}
