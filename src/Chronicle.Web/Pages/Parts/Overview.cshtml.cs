using System.ComponentModel.DataAnnotations;
using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Parts;

public class OverviewModel : PageModel
{
    private readonly AppDbContext _db;

    public OverviewModel(AppDbContext db)
    {
        _db = db;
    }

    public int PartId { get; private set; }
    public int BookId { get; private set; }
    public string BookTitle { get; private set; } = string.Empty;

    [BindProperty]
    public PartInput Input { get; set; } = new();

    public IReadOnlyList<ChildChapter> Chapters { get; private set; } = Array.Empty<ChildChapter>();
    public int TotalWordCount { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var part = await _db.Parts
            .Include(p => p.Book)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (part is null)
        {
            return NotFound();
        }

        PartId = part.Id;
        BookId = part.BookId;
        BookTitle = part.Book.Title;
        Input = new PartInput { Title = part.Title, Synopsis = part.Synopsis, Status = part.Status };

        await LoadChaptersAsync(part.Id);
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(int id)
    {
        var part = await _db.Parts.Include(p => p.Book).FirstOrDefaultAsync(p => p.Id == id);
        if (part is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            PartId = part.Id;
            BookId = part.BookId;
            BookTitle = part.Book.Title;
            await LoadChaptersAsync(part.Id);
            return Page();
        }

        part.Title = Input.Title.Trim();
        part.Synopsis = Input.Synopsis;
        part.Status = Input.Status;
        await _db.SaveChangesAsync();

        TempData["Flash"] = "Part saved.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostAddChapterAsync(int id)
    {
        var part = await _db.Parts.FirstOrDefaultAsync(p => p.Id == id);
        if (part is null)
        {
            return NotFound();
        }

        var next = ((await _db.Chapters.Where(c => c.PartId == id).Select(c => (int?)c.SortOrder).MaxAsync()) ?? -1) + 1;
        var chapter = new Chapter { BookId = part.BookId, PartId = id, Title = "New Chapter", SortOrder = next };
        _db.Chapters.Add(chapter);
        await _db.SaveChangesAsync();

        return RedirectToPage("/Chapters/Overview", new { id = chapter.Id });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var part = await _db.Parts.FirstOrDefaultAsync(p => p.Id == id);
        if (part is null)
        {
            return NotFound();
        }

        _db.Parts.Remove(part);
        await _db.SaveChangesAsync();

        TempData["Flash"] = $"Deleted \u201c{part.Title}\u201d.";
        return RedirectToPage("/Index");
    }

    private async Task LoadChaptersAsync(int partId)
    {
        var chapters = await _db.Chapters
            .Where(c => c.PartId == partId)
            .OrderBy(c => c.SortOrder)
            .Select(c => new { c.Id, c.Title, c.Status, c.Synopsis })
            .ToListAsync();

        var wordCounts = (await _db.Scenes
                .Where(s => s.Chapter.PartId == partId)
                .Select(s => new { s.ChapterId, s.Content })
                .ToListAsync())
            .GroupBy(s => s.ChapterId)
            .ToDictionary(g => g.Key, g => g.Sum(s => WordCountHelper.Count(s.Content)));

        Chapters = chapters.Select(c => new ChildChapter
        {
            Id = c.Id,
            Title = c.Title,
            Status = c.Status,
            SynopsisPreview = Preview(c.Synopsis),
            WordCount = wordCounts.TryGetValue(c.Id, out var wc) ? wc : 0,
        }).ToList();

        TotalWordCount = Chapters.Sum(c => c.WordCount);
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

    public class PartInput
    {
        [Required]
        [StringLength(300)]
        public string Title { get; set; } = string.Empty;

        public string? Synopsis { get; set; }

        public WorkStatus Status { get; set; }
    }

    public class ChildChapter
    {
        public int Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public WorkStatus Status { get; init; }
        public string SynopsisPreview { get; init; } = string.Empty;
        public int WordCount { get; init; }
    }
}
