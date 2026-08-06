using System.ComponentModel.DataAnnotations;
using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Scenes;

public class EditModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly ISnapshotService _snapshots;

    public EditModel(AppDbContext db, ISnapshotService snapshots)
    {
        _db = db;
        _snapshots = snapshots;
    }

    public int SceneId { get; private set; }
    public int ChapterId { get; private set; }
    public string ChapterTitle { get; private set; } = string.Empty;
    public string BookTitle { get; private set; } = string.Empty;
    public int BookId { get; private set; }
    public int WordCount { get; private set; }

    [BindProperty]
    public SceneInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var scene = await _db.Scenes
            .Include(s => s.Chapter).ThenInclude(c => c.Book)
            .FirstOrDefaultAsync(s => s.Id == id);
        if (scene is null)
        {
            return NotFound();
        }

        SetHeader(scene);
        WordCount = WordCountHelper.Count(scene.Content);
        Input = new SceneInput
        {
            Title = scene.Title,
            Synopsis = scene.Synopsis,
            Content = scene.Content,
            Status = scene.Status,
            PointOfView = scene.PointOfView,
            WordCountTarget = scene.WordCountTarget,
            TimelinePosition = scene.TimelinePosition,
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAutoSaveAsync(int id)
    {
        var scene = await _db.Scenes.FirstOrDefaultAsync(s => s.Id == id);
        if (scene is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(Input.Title))
        {
            return BadRequest("Title is required.");
        }

        var wordCount = await SaveSceneAsync(scene);
        return new JsonResult(new { wordCount, savedAt = DateTime.Now.ToString("t") });
    }

    public async Task<IActionResult> OnPostSnapshotAsync(int id, string? label = null)
    {
        var scene = await _db.Scenes.FirstOrDefaultAsync(s => s.Id == id);
        if (scene is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(Input.Title))
        {
            return BadRequest("Title is required.");
        }

        var wordCount = await SaveSceneAsync(scene);
        await _snapshots.CreateAsync(scene.Id, label);

        return new JsonResult(new { wordCount, savedAt = DateTime.Now.ToString("t"), snapshot = true });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var scene = await _db.Scenes.Include(s => s.Chapter).FirstOrDefaultAsync(s => s.Id == id);
        if (scene is null)
        {
            return NotFound();
        }

        var chapterId = scene.ChapterId;
        _db.Scenes.Remove(scene);
        await _db.SaveChangesAsync();

        TempData["Flash"] = $"Deleted \u201c{scene.Title}\u201d.";
        return RedirectToPage("/Chapters/Overview", new { id = chapterId });
    }

    private async Task<int> SaveSceneAsync(Scene scene)
    {
        var previousCount = WordCountHelper.Count(scene.Content);
        var newCount = WordCountHelper.Count(Input.Content);

        scene.Title = Input.Title.Trim();
        scene.Synopsis = Input.Synopsis;
        scene.Content = Input.Content;
        scene.Status = Input.Status;
        scene.PointOfView = Input.PointOfView;
        scene.WordCountTarget = Input.WordCountTarget is > 0 ? Input.WordCountTarget : null;
        scene.TimelinePosition = Input.TimelinePosition;

        await LogWritingSessionAsync(scene.Id, previousCount, newCount);

        await _db.SaveChangesAsync();
        return newCount;
    }

    private async Task LogWritingSessionAsync(int sceneId, int previousCount, int newCount)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var delta = Math.Max(0, newCount - previousCount);

        var session = await _db.WritingSessions
            .FirstOrDefaultAsync(w => w.SceneId == sceneId && w.Date == today);
        if (session is null)
        {
            _db.WritingSessions.Add(new WritingSession
            {
                SceneId = sceneId,
                Date = today,
                WordsWritten = delta,
                WordCountAtEnd = newCount,
            });
        }
        else
        {
            session.WordsWritten += delta;
            session.WordCountAtEnd = newCount;
        }
    }

    private void SetHeader(Scene scene)
    {
        SceneId = scene.Id;
        ChapterId = scene.ChapterId;
        ChapterTitle = scene.Chapter.Title;
        BookTitle = scene.Chapter.Book.Title;
        BookId = scene.Chapter.BookId;
    }

    public class SceneInput
    {
        [Required]
        [StringLength(300)]
        public string Title { get; set; } = string.Empty;

        public string? Synopsis { get; set; }

        public string? Content { get; set; }

        public SceneStatus Status { get; set; }

        [StringLength(200)]
        public string? PointOfView { get; set; }

        [Range(1, 100_000_000, ErrorMessage = "Word-count target must be a positive number.")]
        public int? WordCountTarget { get; set; }

        [StringLength(200)]
        public string? TimelinePosition { get; set; }
    }
}
