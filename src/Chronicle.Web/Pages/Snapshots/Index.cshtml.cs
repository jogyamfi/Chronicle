using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Snapshots;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly ISnapshotService _snapshots;

    public IndexModel(AppDbContext db, ISnapshotService snapshots)
    {
        _db = db;
        _snapshots = snapshots;
    }

    public int SceneId { get; private set; }
    public string SceneTitle { get; private set; } = string.Empty;
    public string ChapterTitle { get; private set; } = string.Empty;
    public int ChapterId { get; private set; }
    public string BookTitle { get; private set; } = string.Empty;
    public int CurrentWordCount { get; private set; }
    public IReadOnlyList<Snapshot> Snapshots { get; private set; } = Array.Empty<Snapshot>();

    public async Task<IActionResult> OnGetAsync(int sceneId)
    {
        if (!await LoadAsync(sceneId))
        {
            return NotFound();
        }

        return Page();
    }

    public async Task<IActionResult> OnPostRestoreAsync(int id)
    {
        var sceneId = await _snapshots.RestoreAsync(id);
        if (sceneId is null)
        {
            return NotFound();
        }

        TempData["Flash"] = "Snapshot restored. The previous content was saved as a \u201cBefore restore\u201d snapshot.";
        return RedirectToPage("/Scenes/Edit", new { id = sceneId.Value });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var sceneId = await _snapshots.DeleteAsync(id);
        if (sceneId is null)
        {
            return NotFound();
        }

        TempData["Flash"] = "Snapshot deleted.";
        return RedirectToPage(new { sceneId = sceneId.Value });
    }

    private async Task<bool> LoadAsync(int sceneId)
    {
        var scene = await _db.Scenes
            .Include(s => s.Chapter).ThenInclude(c => c.Book)
            .FirstOrDefaultAsync(s => s.Id == sceneId);
        if (scene is null)
        {
            return false;
        }

        SceneId = scene.Id;
        SceneTitle = scene.Title;
        ChapterId = scene.ChapterId;
        ChapterTitle = scene.Chapter.Title;
        BookTitle = scene.Chapter.Book.Title;
        CurrentWordCount = WordCountHelper.Count(scene.Content);

        Snapshots = await _db.Snapshots
            .Where(s => s.SceneId == sceneId)
            .OrderByDescending(s => s.SavedAt)
            .ToListAsync();

        return true;
    }
}
