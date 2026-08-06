using System.ComponentModel.DataAnnotations;
using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.PlotThreads;

public class OverviewModel : PageModel
{
    private readonly AppDbContext _db;

    public OverviewModel(AppDbContext db)
    {
        _db = db;
    }

    public int ThreadId { get; private set; }
    public int BookId { get; private set; }
    public string BookTitle { get; private set; } = string.Empty;

    [BindProperty]
    public ThreadInput Input { get; set; } = new();

    public IReadOnlyList<LinkedScene> LinkedScenes { get; private set; } = Array.Empty<LinkedScene>();
    public IReadOnlyList<SelectListItem> UnlinkedScenes { get; private set; } = Array.Empty<SelectListItem>();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var thread = await _db.PlotThreads.Include(t => t.Book).FirstOrDefaultAsync(t => t.Id == id);
        if (thread is null)
        {
            return NotFound();
        }

        SetHeader(thread);
        Input = new ThreadInput
        {
            Name = thread.Name,
            Description = thread.Description,
            Color = thread.Color ?? "#0d6efd",
        };

        await LoadScenesAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(int id)
    {
        var thread = await _db.PlotThreads.Include(t => t.Book).FirstOrDefaultAsync(t => t.Id == id);
        if (thread is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            SetHeader(thread);
            await LoadScenesAsync();
            return Page();
        }

        thread.Name = Input.Name.Trim();
        thread.Description = string.IsNullOrWhiteSpace(Input.Description) ? null : Input.Description.Trim();
        thread.Color = NormalizeColor(Input.Color);
        await _db.SaveChangesAsync();

        TempData["Flash"] = "Plot thread saved.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostLinkAsync(int id, int sceneId)
    {
        var thread = await _db.PlotThreads.FirstOrDefaultAsync(t => t.Id == id);
        if (thread is null)
        {
            return NotFound();
        }

        var validScene = await _db.Scenes.AnyAsync(s => s.Id == sceneId && s.Chapter.BookId == thread.BookId);
        var alreadyLinked = await _db.PlotThreadScenes.AnyAsync(x => x.PlotThreadId == id && x.SceneId == sceneId);
        if (validScene && !alreadyLinked)
        {
            _db.PlotThreadScenes.Add(new PlotThreadScene { PlotThreadId = id, SceneId = sceneId });
            await _db.SaveChangesAsync();
        }

        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostUnlinkAsync(int id, int sceneId)
    {
        var link = await _db.PlotThreadScenes.FirstOrDefaultAsync(x => x.PlotThreadId == id && x.SceneId == sceneId);
        if (link is not null)
        {
            _db.PlotThreadScenes.Remove(link);
            await _db.SaveChangesAsync();
        }

        return RedirectToPage(new { id });
    }

    private void SetHeader(PlotThread thread)
    {
        ThreadId = thread.Id;
        BookId = thread.BookId;
        BookTitle = thread.Book.Title;
    }

    private async Task LoadScenesAsync()
    {
        var linkedIds = await _db.PlotThreadScenes
            .Where(x => x.PlotThreadId == ThreadId)
            .Select(x => x.SceneId)
            .ToListAsync();
        var linkedSet = linkedIds.ToHashSet();

        var ordered = await StoryOrder.ForBookAsync(_db, BookId);

        LinkedScenes = ordered
            .Where(s => linkedSet.Contains(s.SceneId))
            .Select(s => new LinkedScene(s.SceneId, s.SceneTitle, s.ChapterTitle))
            .ToList();

        UnlinkedScenes = ordered
            .Where(s => !linkedSet.Contains(s.SceneId))
            .Select(s => new SelectListItem
            {
                Value = s.SceneId.ToString(),
                Text = $"{s.ChapterTitle} \u2014 {s.SceneTitle}",
            })
            .ToList();
    }

    private static string? NormalizeColor(string? color)
    {
        if (string.IsNullOrWhiteSpace(color))
        {
            return null;
        }

        var trimmed = color.Trim();
        return System.Text.RegularExpressions.Regex.IsMatch(trimmed, "^#[0-9a-fA-F]{6}$") ? trimmed : null;
    }

    public record LinkedScene(int SceneId, string SceneTitle, string ChapterTitle);

    public class ThreadInput
    {
        [Required]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string? Color { get; set; }
    }
}
