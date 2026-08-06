using Chronicle.Web.Data;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Books;

public class EditModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly ICoverImageService _coverImages;

    public EditModel(AppDbContext db, ICoverImageService coverImages)
    {
        _db = db;
        _coverImages = coverImages;
    }

    [BindProperty]
    public BookInputModel Input { get; set; } = new();

    [BindProperty]
    public IFormFile? CoverImage { get; set; }

    [BindProperty]
    public bool RemoveCover { get; set; }

    public int BookId { get; private set; }
    public string? CoverImagePath { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var book = await _db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
        if (book is null)
        {
            return NotFound();
        }

        BookId = book.Id;
        CoverImagePath = book.CoverImagePath;
        Input = new BookInputModel
        {
            Title = book.Title,
            Subtitle = book.Subtitle,
            Description = book.Description,
            Genre = book.Genre,
            WordCountTarget = book.WordCountTarget,
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == id);
        if (book is null)
        {
            return NotFound();
        }

        BookId = book.Id;
        CoverImagePath = book.CoverImagePath;

        if (!ModelState.IsValid)
        {
            return Page();
        }

        book.Title = Input.Title.Trim();
        book.Subtitle = string.IsNullOrWhiteSpace(Input.Subtitle) ? null : Input.Subtitle.Trim();
        book.Description = string.IsNullOrWhiteSpace(Input.Description) ? null : Input.Description;
        book.Genre = string.IsNullOrWhiteSpace(Input.Genre) ? null : Input.Genre.Trim();
        book.WordCountTarget = Input.WordCountTarget;

        if (CoverImage is { Length: > 0 })
        {
            try
            {
                var newPath = await _coverImages.SaveAsync(CoverImage);
                _coverImages.Delete(book.CoverImagePath);
                book.CoverImagePath = newPath;
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(nameof(CoverImage), ex.Message);
                return Page();
            }
        }
        else if (RemoveCover)
        {
            _coverImages.Delete(book.CoverImagePath);
            book.CoverImagePath = null;
        }

        await _db.SaveChangesAsync();

        TempData["Flash"] = $"Saved \u201c{book.Title}\u201d.";
        return RedirectToPage("Index");
    }
}
