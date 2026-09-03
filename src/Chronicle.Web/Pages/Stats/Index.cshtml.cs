using Chronicle.Web.Data;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Stats;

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

    private const int RecentDays = 30;

    public int? BookId { get; private set; }
    public string BookTitle { get; private set; } = string.Empty;
    public BookStats Stats { get; private set; } = BookStats.Empty;

    public IReadOnlyList<string> ChartLabels { get; private set; } = Array.Empty<string>();
    public IReadOnlyList<int> ChartValues { get; private set; } = Array.Empty<int>();

    public int RecentTotal { get; private set; }
    public int RecentAverage { get; private set; }
    public int BestDay { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        BookId = await _currentBook.GetIdAsync();
        if (BookId is null)
        {
            return Page();
        }

        BookTitle = await _db.Books.Where(b => b.Id == BookId).Select(b => b.Title).FirstOrDefaultAsync() ?? string.Empty;
        Stats = await _stats.GetBookStatsAsync(BookId.Value, RecentDays);

        ChartLabels = Stats.RecentDays.Select(d => d.Date.ToString("MMM d")).ToList();
        ChartValues = Stats.RecentDays.Select(d => d.Words).ToList();

        RecentTotal = ChartValues.Sum();
        RecentAverage = ChartValues.Count > 0 ? (int)Math.Round(RecentTotal / (double)ChartValues.Count) : 0;
        BestDay = ChartValues.Count > 0 ? ChartValues.Max() : 0;

        return Page();
    }
}
