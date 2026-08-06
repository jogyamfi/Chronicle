using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using DiffPlex.DiffBuilder.Model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Snapshots;

public class DetailModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly ISnapshotService _snapshots;

    public DetailModel(AppDbContext db, ISnapshotService snapshots)
    {
        _db = db;
        _snapshots = snapshots;
    }

    public int SnapshotId { get; private set; }
    public int SceneId { get; private set; }
    public string SceneTitle { get; private set; } = string.Empty;
    public int ChapterId { get; private set; }
    public string ChapterTitle { get; private set; } = string.Empty;
    public string BookTitle { get; private set; } = string.Empty;

    public DateTime SavedAt { get; private set; }
    public string? Label { get; private set; }
    public int WordCount { get; private set; }
    public int CurrentWordCount { get; private set; }
    public string? SnapshotContent { get; private set; }

    public string Tab { get; private set; } = "preview";
    public SideBySideDiffModel? Diff { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, string? tab = null)
    {
        var snapshot = await _db.Snapshots
            .Include(s => s.Scene).ThenInclude(sc => sc.Chapter).ThenInclude(c => c.Book)
            .FirstOrDefaultAsync(s => s.Id == id);
        if (snapshot?.Scene is null)
        {
            return NotFound();
        }

        var scene = snapshot.Scene;
        SnapshotId = snapshot.Id;
        SceneId = scene.Id;
        SceneTitle = scene.Title;
        ChapterId = scene.ChapterId;
        ChapterTitle = scene.Chapter.Title;
        BookTitle = scene.Chapter.Book.Title;

        SavedAt = snapshot.SavedAt;
        Label = snapshot.Label;
        WordCount = snapshot.WordCount;
        CurrentWordCount = WordCountHelper.Count(scene.Content);
        SnapshotContent = snapshot.Content;

        Tab = tab == "diff" ? "diff" : "preview";
        if (Tab == "diff")
        {
            // Diff shows changes needed to turn the snapshot into the current content.
            Diff = _snapshots.BuildDiff(snapshot.Content, scene.Content);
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
}
