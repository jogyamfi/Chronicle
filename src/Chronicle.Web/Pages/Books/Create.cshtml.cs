using Chronicle.Web.Configuration;
using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Chronicle.Web.Pages.Books;

public class CreateModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly ICoverImageService _coverImages;
    private readonly ICurrentBookAccessor _currentBook;
    private readonly WorkspaceLimitsOptions _limits;

    public CreateModel(
        AppDbContext db, ICoverImageService coverImages, ICurrentBookAccessor currentBook, IOptions<WorkspaceLimitsOptions> limits)
    {
        _db = db;
        _coverImages = coverImages;
        _currentBook = currentBook;
        _limits = limits.Value;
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

        if (await _db.Books.CountAsync() >= _limits.MaxBooksPerWorkspace)
        {
            ModelState.AddModelError(string.Empty,
                $"This workspace has reached its limit of {_limits.MaxBooksPerWorkspace} books.");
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

        _currentBook.SetId(book.Id);

        TempData["Flash"] = $"Created \u201c{book.Title}\u201d.";
        return RedirectToPage("Index");
    }
}
