using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Search;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly ISearchService _search;
    private readonly ICurrentBookAccessor _currentBook;

    public IndexModel(AppDbContext db, ISearchService search, ICurrentBookAccessor currentBook)
    {
        _db = db;
        _search = search;
        _currentBook = currentBook;
    }

    [BindProperty(SupportsGet = true, Name = "q")]
    public string? Query { get; set; }

    [BindProperty(SupportsGet = true, Name = "tag")]
    public int? TagId { get; set; }

    [BindProperty(SupportsGet = true, Name = "status")]
    public SceneStatus? Status { get; set; }

    [BindProperty(SupportsGet = true, Name = "thread")]
    public int? ThreadId { get; set; }

    public int? BookId { get; private set; }
    public string BookTitle { get; private set; } = string.Empty;

    public SearchResults? Results { get; private set; }
    public IReadOnlyList<FilteredScene> FilteredScenes { get; private set; } = Array.Empty<FilteredScene>();
    public bool HasFilters => TagId is not null || Status is not null || ThreadId is not null;

    public IReadOnlyList<(int Id, string Name)> Tags { get; private set; } = Array.Empty<(int, string)>();
    public IReadOnlyList<(int Id, string Name)> Threads { get; private set; } = Array.Empty<(int, string)>();

    public async Task<IActionResult> OnGetAsync()
    {
        BookId = await _currentBook.GetIdAsync();
        if (BookId is null)
        {
            return Page();
        }

        BookTitle = await _db.Books.Where(b => b.Id == BookId).Select(b => b.Title).FirstOrDefaultAsync() ?? string.Empty;

        Tags = (await _db.Tags.Where(t => t.BookId == BookId).OrderBy(t => t.Name)
            .Select(t => new { t.Id, t.Name }).ToListAsync())
            .Select(t => (t.Id, t.Name)).ToList();
        Threads = (await _db.PlotThreads.Where(t => t.BookId == BookId).OrderBy(t => t.Name)
            .Select(t => new { t.Id, t.Name }).ToListAsync())
            .Select(t => (t.Id, t.Name)).ToList();

        if (!string.IsNullOrWhiteSpace(Query))
        {
            Results = await _search.SearchAsync(BookId.Value, Query);
        }

        if (HasFilters)
        {
            FilteredScenes = await LoadFilteredScenesAsync(BookId.Value);
        }

        return Page();
    }

    private async Task<IReadOnlyList<FilteredScene>> LoadFilteredScenesAsync(int bookId)
    {
        var query = _db.Scenes.Where(s => s.Chapter.BookId == bookId);

        if (Status is SceneStatus status)
        {
            query = query.Where(s => s.Status == status);
        }

        if (TagId is int tagId)
        {
            query = query.Where(s => s.SceneTags.Any(st => st.TagId == tagId));
        }

        if (ThreadId is int threadId)
        {
            query = query.Where(s => s.PlotThreadScenes.Any(pt => pt.PlotThreadId == threadId));
        }

        return await query
            .OrderBy(s => s.Chapter.SortOrder)
            .ThenBy(s => s.SortOrder)
            .Select(s => new FilteredScene(s.Id, s.Title, s.Chapter.Title, s.Status))
            .ToListAsync();
    }

    public record FilteredScene(int SceneId, string Title, string ChapterTitle, SceneStatus Status);
}
