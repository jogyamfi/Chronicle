using System.ComponentModel.DataAnnotations;
using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Chapters;

public class OverviewModel : PageModel
{
    private readonly AppDbContext _db;

    public OverviewModel(AppDbContext db)
    {
        _db = db;
    }

    public int ChapterId { get; private set; }
    public int BookId { get; private set; }
    public string BookTitle { get; private set; } = string.Empty;

    [BindProperty]
    public ChapterInput Input { get; set; } = new();

    public IReadOnlyList<ChildScene> Scenes { get; private set; } = Array.Empty<ChildScene>();
    public IReadOnlyList<SelectListItem> PartOptions { get; private set; } = Array.Empty<SelectListItem>();
    public int TotalWordCount { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var chapter = await _db.Chapters.Include(c => c.Book).FirstOrDefaultAsync(c => c.Id == id);
        if (chapter is null)
        {
            return NotFound();
        }

        SetHeader(chapter);
        Input = new ChapterInput
        {
            Title = chapter.Title,
            Synopsis = chapter.Synopsis,
            Status = chapter.Status,
            WordCountTarget = chapter.WordCountTarget,
            PartId = chapter.PartId,
        };

        await LoadRelatedAsync(chapter);
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(int id)
    {
        var chapter = await _db.Chapters.Include(c => c.Book).FirstOrDefaultAsync(c => c.Id == id);
        if (chapter is null)
        {
            return NotFound();
        }

        if (Input.PartId is int pid && !await _db.Parts.AnyAsync(p => p.Id == pid && p.BookId == chapter.BookId))
        {
            ModelState.AddModelError("Input.PartId", "Selected part is not part of this book.");
        }

        if (!ModelState.IsValid)
        {
            SetHeader(chapter);
            await LoadRelatedAsync(chapter);
            return Page();
        }

        chapter.Title = Input.Title.Trim();
        chapter.Synopsis = Input.Synopsis;
        chapter.Status = Input.Status;
        chapter.WordCountTarget = Input.WordCountTarget;
        chapter.PartId = Input.PartId;
        await _db.SaveChangesAsync();

        TempData["Flash"] = "Chapter saved.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostAddSceneAsync(int id)
    {
        var chapter = await _db.Chapters.FirstOrDefaultAsync(c => c.Id == id);
        if (chapter is null)
        {
            return NotFound();
        }

        var next = ((await _db.Scenes.Where(s => s.ChapterId == id).Select(s => (int?)s.SortOrder).MaxAsync()) ?? -1) + 1;
        var scene = new Scene { ChapterId = id, Title = "New Scene", SortOrder = next };
        _db.Scenes.Add(scene);
        await _db.SaveChangesAsync();

        return RedirectToPage("/Scenes/Edit", new { id = scene.Id });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var chapter = await _db.Chapters.FirstOrDefaultAsync(c => c.Id == id);
        if (chapter is null)
        {
            return NotFound();
        }

        _db.Chapters.Remove(chapter);
        await _db.SaveChangesAsync();

        TempData["Flash"] = $"Deleted \u201c{chapter.Title}\u201d.";
        return RedirectToPage("/Index");
    }

    private void SetHeader(Chapter chapter)
    {
        ChapterId = chapter.Id;
        BookId = chapter.BookId;
        BookTitle = chapter.Book.Title;
    }

    private async Task LoadRelatedAsync(Chapter chapter)
    {
        var scenes = await _db.Scenes
            .Where(s => s.ChapterId == chapter.Id)
            .OrderBy(s => s.SortOrder)
            .Select(s => new { s.Id, s.Title, s.Status, s.Synopsis, s.Content })
            .ToListAsync();

        Scenes = scenes.Select(s => new ChildScene
        {
            Id = s.Id,
            Title = s.Title,
            Status = s.Status,
            SynopsisPreview = Preview(s.Synopsis),
            WordCount = WordCountHelper.Count(s.Content),
        }).ToList();

        TotalWordCount = Scenes.Sum(s => s.WordCount);

        var parts = await _db.Parts
            .Where(p => p.BookId == chapter.BookId)
            .OrderBy(p => p.SortOrder)
            .Select(p => new SelectListItem { Value = p.Id.ToString(), Text = p.Title })
            .ToListAsync();
        parts.Insert(0, new SelectListItem { Value = string.Empty, Text = "\u2014 No part (directly in book) \u2014" });
        PartOptions = parts;
    }

    private static string Preview(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var flat = text.ReplaceLineEndings(" ").Trim();
        return flat.Length <= 140 ? flat : flat[..140] + "\u2026";
    }

    public class ChapterInput
    {
        [Required]
        [StringLength(300)]
        public string Title { get; set; } = string.Empty;

        public string? Synopsis { get; set; }

        public WorkStatus Status { get; set; }

        [Range(1, 100_000_000, ErrorMessage = "Word-count target must be a positive number.")]
        public int? WordCountTarget { get; set; }

        public int? PartId { get; set; }
    }

    public class ChildScene
    {
        public int Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public SceneStatus Status { get; init; }
        public string SynopsisPreview { get; init; } = string.Empty;
        public int WordCount { get; init; }
    }
}
