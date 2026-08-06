using Chronicle.Web.Data;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Books;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly ICoverImageService _coverImages;

    public IndexModel(AppDbContext db, ICoverImageService coverImages)
    {
        _db = db;
        _coverImages = coverImages;
    }

    public IReadOnlyList<BookSummary> BooksList { get; private set; } = Array.Empty<BookSummary>();
    public int? CurrentBookId { get; private set; }

    public async Task OnGetAsync()
    {
        CurrentBookId = ReadCurrentBookId();

        var books = await _db.Books
            .OrderBy(b => b.Title)
            .Select(b => new
            {
                b.Id,
                b.Title,
                b.Subtitle,
                b.Genre,
                b.CoverImagePath,
                b.WordCountTarget,
                b.UpdatedAt,
            })
            .ToListAsync();

        // Load scene contents grouped by book so word counts can be computed in memory.
        var sceneRows = await _db.Scenes
            .Select(s => new { s.Chapter.BookId, s.Content })
            .ToListAsync();

        var wordCounts = sceneRows
            .GroupBy(r => r.BookId)
            .ToDictionary(g => g.Key, g => g.Sum(r => WordCountHelper.Count(r.Content)));

        BooksList = books.Select(b => new BookSummary
        {
            Id = b.Id,
            Title = b.Title,
            Subtitle = b.Subtitle,
            Genre = b.Genre,
            CoverImagePath = b.CoverImagePath,
            WordCountTarget = b.WordCountTarget,
            UpdatedAt = b.UpdatedAt,
            WordCount = wordCounts.TryGetValue(b.Id, out var count) ? count : 0,
        }).ToList();
    }

    public async Task<IActionResult> OnPostSetCurrentAsync(int id)
    {
        var exists = await _db.Books.AnyAsync(b => b.Id == id);
        if (exists)
        {
            SetCurrentBookCookie(id);
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == id);
        if (book is null)
        {
            return RedirectToPage();
        }

        _coverImages.Delete(book.CoverImagePath);
        _db.Books.Remove(book);
        await _db.SaveChangesAsync();

        if (ReadCurrentBookId() == id)
        {
            Response.Cookies.Delete("CurrentBookId");
        }

        TempData["Flash"] = $"Deleted \u201c{book.Title}\u201d.";
        return RedirectToPage();
    }

    private int? ReadCurrentBookId() =>
        int.TryParse(Request.Cookies["CurrentBookId"], out var id) ? id : null;

    private void SetCurrentBookCookie(int id) =>
        Response.Cookies.Append("CurrentBookId", id.ToString(), new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            IsEssential = true,
            Expires = DateTimeOffset.UtcNow.AddYears(1),
        });

    public class BookSummary
    {
        public int Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public string? Subtitle { get; init; }
        public string? Genre { get; init; }
        public string? CoverImagePath { get; init; }
        public int? WordCountTarget { get; init; }
        public DateTime UpdatedAt { get; init; }
        public int WordCount { get; init; }

        public int ProgressPercent =>
            WordCountTarget is > 0 ? (int)Math.Min(100, Math.Round(WordCount * 100.0 / WordCountTarget.Value)) : 0;
    }
}
