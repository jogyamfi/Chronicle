using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Chronicle.Web.Pages.Books;

public class CreateModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly ICoverImageService _coverImages;

    public CreateModel(AppDbContext db, ICoverImageService coverImages)
    {
        _db = db;
        _coverImages = coverImages;
    }

    [BindProperty]
    public BookInputModel Input { get; set; } = new();

    [BindProperty]
    public IFormFile? CoverImage { get; set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var book = new Book
        {
            Title = Input.Title.Trim(),
            Subtitle = string.IsNullOrWhiteSpace(Input.Subtitle) ? null : Input.Subtitle.Trim(),
            Description = string.IsNullOrWhiteSpace(Input.Description) ? null : Input.Description,
            Genre = string.IsNullOrWhiteSpace(Input.Genre) ? null : Input.Genre.Trim(),
            WordCountTarget = Input.WordCountTarget,
        };

        if (CoverImage is { Length: > 0 })
        {
            try
            {
                book.CoverImagePath = await _coverImages.SaveAsync(CoverImage);
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(nameof(CoverImage), ex.Message);
                return Page();
            }
        }

        _db.Books.Add(book);
        await _db.SaveChangesAsync();

        Response.Cookies.Append("CurrentBookId", book.Id.ToString(), new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            IsEssential = true,
            Expires = DateTimeOffset.UtcNow.AddYears(1),
        });

        TempData["Flash"] = $"Created \u201c{book.Title}\u201d.";
        return RedirectToPage("Index");
    }
}
