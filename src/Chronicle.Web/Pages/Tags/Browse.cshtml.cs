using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Tags;

public class BrowseModel : PageModel
{
    private readonly AppDbContext _db;

    public BrowseModel(AppDbContext db)
    {
        _db = db;
    }

    public string BookTitle { get; private set; } = string.Empty;
    public bool TagFound { get; private set; }
    public string TagName { get; private set; } = string.Empty;
    public string? TagColor { get; private set; }

    public IReadOnlyList<TaggedScene> Scenes { get; private set; } = Array.Empty<TaggedScene>();
    public IReadOnlyList<TaggedItem> Chapters { get; private set; } = Array.Empty<TaggedItem>();
    public IReadOnlyList<TaggedItem> Characters { get; private set; } = Array.Empty<TaggedItem>();
    public IReadOnlyList<TaggedItem> Locations { get; private set; } = Array.Empty<TaggedItem>();

    public int TotalCount => Scenes.Count + Chapters.Count + Characters.Count + Locations.Count;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var tag = await _db.Tags.Where(t => t.Id == id)
            .Select(t => new { t.Name, t.Color, t.BookId })
            .FirstOrDefaultAsync();
        if (tag is null)
        {
            return NotFound();
        }

        TagFound = true;
        TagName = tag.Name;
        TagColor = tag.Color;
        BookTitle = await _db.Books.Where(b => b.Id == tag.BookId).Select(b => b.Title).FirstOrDefaultAsync() ?? string.Empty;

        Scenes = await _db.SceneTags
            .Where(st => st.TagId == id)
            .OrderBy(st => st.Scene.Chapter.SortOrder).ThenBy(st => st.Scene.SortOrder)
            .Select(st => new TaggedScene(st.SceneId, st.Scene.Title, st.Scene.Chapter.Title))
            .ToListAsync();

        Chapters = await _db.ChapterTags
            .Where(ct => ct.TagId == id)
            .OrderBy(ct => ct.Chapter.SortOrder)
            .Select(ct => new TaggedItem(ct.ChapterId, ct.Chapter.Title))
            .ToListAsync();

        Characters = await _db.CharacterTags
            .Where(ct => ct.TagId == id)
            .OrderBy(ct => ct.Character.Name)
            .Select(ct => new TaggedItem(ct.CharacterId, ct.Character.Name))
            .ToListAsync();

        Locations = await _db.LocationTags
            .Where(lt => lt.TagId == id)
            .OrderBy(lt => lt.Location.Name)
            .Select(lt => new TaggedItem(lt.LocationId, lt.Location.Name))
            .ToListAsync();

        return Page();
    }

    public record TaggedScene(int Id, string Title, string ChapterTitle);
    public record TaggedItem(int Id, string Name);
}
