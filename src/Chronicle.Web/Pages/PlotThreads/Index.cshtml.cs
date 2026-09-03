using System.ComponentModel.DataAnnotations;
using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.PlotThreads;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly ICurrentBookAccessor _currentBook;

    public IndexModel(AppDbContext db, ICurrentBookAccessor currentBook)
    {
        _db = db;
        _currentBook = currentBook;
    }

    public int? BookId { get; private set; }
    public string BookTitle { get; private set; } = string.Empty;
    public IReadOnlyList<ThreadRow> Threads { get; private set; } = Array.Empty<ThreadRow>();

    [BindProperty]
    public ThreadInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        if (!await LoadBookAsync())
        {
            return Page();
        }

        await LoadThreadsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!await LoadBookAsync())
        {
            return Page();
        }

        if (!ModelState.IsValid)
        {
            await LoadThreadsAsync();
            return Page();
        }

        _db.PlotThreads.Add(new PlotThread
        {
            BookId = BookId!.Value,
            Name = Input.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(Input.Description) ? null : Input.Description.Trim(),
            Color = NormalizeColor(Input.Color),
        });
        await _db.SaveChangesAsync();

        TempData["Flash"] = $"Added plot thread \u201c{Input.Name.Trim()}\u201d.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var thread = await _db.PlotThreads.FirstOrDefaultAsync(t => t.Id == id);
        if (thread is not null)
        {
            _db.PlotThreads.Remove(thread);
            await _db.SaveChangesAsync();
            TempData["Flash"] = $"Deleted plot thread \u201c{thread.Name}\u201d.";
        }

        return RedirectToPage();
    }

    private async Task<bool> LoadBookAsync()
    {
        BookId = await _currentBook.GetIdAsync();
        if (BookId is null)
        {
            return false;
        }

        BookTitle = await _db.Books.Where(b => b.Id == BookId).Select(b => b.Title).FirstOrDefaultAsync() ?? string.Empty;
        return true;
    }

    private async Task LoadThreadsAsync()
    {
        Threads = await _db.PlotThreads
            .Where(t => t.BookId == BookId)
            .OrderBy(t => t.Name)
            .Select(t => new ThreadRow
            {
                Id = t.Id,
                Name = t.Name,
                Description = t.Description,
                Color = t.Color,
                SceneCount = t.PlotThreadScenes.Count,
            })
            .ToListAsync();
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

    public class ThreadInput
    {
        [Required]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string? Color { get; set; }
    }

    public class ThreadRow
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string? Description { get; init; }
        public string? Color { get; init; }
        public int SceneCount { get; init; }
    }
}
