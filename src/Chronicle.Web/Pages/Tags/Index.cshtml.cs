using System.ComponentModel.DataAnnotations;
using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Tags;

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
    public IReadOnlyList<TagRow> TagRows { get; private set; } = Array.Empty<TagRow>();

    [BindProperty]
    public TagInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        if (!await LoadBookAsync())
        {
            return Page();
        }

        await LoadTagsAsync();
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
            await LoadTagsAsync();
            return Page();
        }

        var name = Input.Name.Trim();
        if (await _db.Tags.AnyAsync(t => t.BookId == BookId && t.Name == name))
        {
            ModelState.AddModelError("Input.Name", "A tag with that name already exists.");
            await LoadTagsAsync();
            return Page();
        }

        _db.Tags.Add(new Tag { BookId = BookId!.Value, Name = name, Color = NormalizeColor(Input.Color) });
        await _db.SaveChangesAsync();

        TempData["Flash"] = $"Added tag \u201c{name}\u201d.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUpdateAsync(int id, string name, string? color)
    {
        var tag = await _db.Tags.FirstOrDefaultAsync(t => t.Id == id);
        if (tag is null)
        {
            return RedirectToPage();
        }

        var trimmed = (name ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            TempData["Flash"] = "Tag name is required.";
            return RedirectToPage();
        }

        if (await _db.Tags.AnyAsync(t => t.BookId == tag.BookId && t.Name == trimmed && t.Id != id))
        {
            TempData["Flash"] = "A tag with that name already exists.";
            return RedirectToPage();
        }

        tag.Name = trimmed;
        tag.Color = NormalizeColor(color);
        await _db.SaveChangesAsync();

        TempData["Flash"] = "Tag updated.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var tag = await _db.Tags.FirstOrDefaultAsync(t => t.Id == id);
        if (tag is not null)
        {
            _db.Tags.Remove(tag);
            await _db.SaveChangesAsync();
            TempData["Flash"] = $"Deleted tag \u201c{tag.Name}\u201d.";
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

    private async Task LoadTagsAsync()
    {
        TagRows = await _db.Tags
            .Where(t => t.BookId == BookId)
            .OrderBy(t => t.Name)
            .Select(t => new TagRow
            {
                Id = t.Id,
                Name = t.Name,
                Color = t.Color,
                UsageCount = t.SceneTags.Count + t.ChapterTags.Count + t.CharacterTags.Count + t.LocationTags.Count,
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

    public class TagInput
    {
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        public string? Color { get; set; }
    }

    public class TagRow
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string? Color { get; init; }
        public int UsageCount { get; init; }
    }
}
