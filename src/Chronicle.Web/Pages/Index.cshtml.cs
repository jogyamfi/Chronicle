using Chronicle.Web.Data;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IStatsService _stats;

    public IndexModel(AppDbContext db, IStatsService stats)
    {
        _db = db;
        _stats = stats;
    }

    public string SampleMarkdown { get; private set; } = string.Empty;

    public int? BookId { get; private set; }
    public string BookTitle { get; private set; } = string.Empty;
    public BookStats? Stats { get; private set; }

    public async Task OnGetAsync(int? bookId)
    {
        if (bookId is int id)
        {
            Response.Cookies.Append("CurrentBookId", id.ToString(), new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Lax,
                IsEssential = true,
                Expires = DateTimeOffset.UtcNow.AddYears(1),
            });
        }

        BookId = await CurrentBook.ResolveIdAsync(_db, Request);
        if (BookId is int currentBookId)
        {
            BookTitle = await _db.Books.Where(b => b.Id == currentBookId).Select(b => b.Title).FirstOrDefaultAsync() ?? string.Empty;
            Stats = await _stats.GetBookStatsAsync(currentBookId);
        }

        SampleMarkdown =
            "## Getting started\n\n" +
            "1. Create a **Book** from the book menu.\n" +
            "2. Build its structure in the **binder**.\n" +
            "3. Start *writing* your first scene.\n\n" +
            "> Chronicle keeps everything in a local database — no internet required.";
    }
}
