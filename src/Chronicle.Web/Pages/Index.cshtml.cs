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
    private readonly ICurrentBookAccessor _currentBook;

    public IndexModel(AppDbContext db, IStatsService stats, ICurrentBookAccessor currentBook)
    {
        _db = db;
        _stats = stats;
        _currentBook = currentBook;
    }

    public string SampleMarkdown { get; private set; } = string.Empty;

    public int? BookId { get; private set; }
    public string BookTitle { get; private set; } = string.Empty;
    public BookStats? Stats { get; private set; }

    public async Task OnGetAsync(int? bookId)
    {
        // Validate before trusting a caller-supplied id: Books is workspace-filtered, so this also
        // rejects another workspace's id.
        if (bookId is int id && await _db.Books.AnyAsync(b => b.Id == id))
        {
            _currentBook.SetId(id);
            BookId = id;
        }
        else
        {
            BookId = await _currentBook.GetIdAsync();
        }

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
