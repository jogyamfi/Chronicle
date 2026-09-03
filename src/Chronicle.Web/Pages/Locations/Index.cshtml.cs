using Chronicle.Web.Data;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Locations;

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
    public IReadOnlyList<LocationRow> Locations { get; private set; } = Array.Empty<LocationRow>();

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        BookId = await _currentBook.GetIdAsync();
        if (BookId is null)
        {
            return Page();
        }

        BookTitle = await _db.Books.Where(b => b.Id == BookId).Select(b => b.Title).FirstOrDefaultAsync() ?? string.Empty;

        var query = _db.Locations.Where(l => l.BookId == BookId);
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim();
            query = query.Where(l => l.Name.Contains(term));
        }

        Locations = await query
            .OrderBy(l => l.Name)
            .Select(l => new LocationRow
            {
                Id = l.Id,
                Name = l.Name,
                ImagePath = l.ImagePath,
                SceneCount = l.SceneLocations.Count,
            })
            .ToListAsync();

        return Page();
    }

    public class LocationRow
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string? ImagePath { get; init; }
        public int SceneCount { get; init; }
    }
}
