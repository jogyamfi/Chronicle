using System.ComponentModel.DataAnnotations;
using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Locations;

public class CreateModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly ICurrentBookAccessor _currentBook;

    public CreateModel(AppDbContext db, ICurrentBookAccessor currentBook)
    {
        _db = db;
        _currentBook = currentBook;
    }

    public int? BookId { get; private set; }
    public string BookTitle { get; private set; } = string.Empty;

    [BindProperty]
    public LocationInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        await LoadBookAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadBookAsync();
        if (BookId is null)
        {
            return Page();
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var location = new Location
        {
            BookId = BookId.Value,
            Name = Input.Name.Trim(),
        };
        _db.Locations.Add(location);
        await _db.SaveChangesAsync();

        TempData["Flash"] = $"Created \u201c{location.Name}\u201d.";
        return RedirectToPage("Edit", new { id = location.Id });
    }

    private async Task LoadBookAsync()
    {
        BookId = await _currentBook.GetIdAsync();
        if (BookId is not null)
        {
            BookTitle = await _db.Books.Where(b => b.Id == BookId).Select(b => b.Title).FirstOrDefaultAsync() ?? string.Empty;
        }
    }

    public class LocationInput
    {
        [Required]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;
    }
}
