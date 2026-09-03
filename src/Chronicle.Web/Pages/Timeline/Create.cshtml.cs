using System.ComponentModel.DataAnnotations;
using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Timeline;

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

    public IReadOnlyList<SelectListItem> Scenes { get; private set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<SelectListItem> Characters { get; private set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<SelectListItem> Locations { get; private set; } = Array.Empty<SelectListItem>();

    [BindProperty]
    public TimelineEventInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        await LoadBookAsync();
        if (BookId is null)
        {
            return Page();
        }

        Input.SortOrder = await NextSortOrderAsync(BookId.Value);
        await LoadOptionsAsync();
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
            await LoadOptionsAsync();
            return Page();
        }

        var timelineEvent = new TimelineEvent
        {
            BookId = BookId.Value,
            Title = Input.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(Input.Description) ? null : Input.Description.Trim(),
            ChronologicalDate = string.IsNullOrWhiteSpace(Input.ChronologicalDate) ? null : Input.ChronologicalDate.Trim(),
            SortOrder = Input.SortOrder,
            LinkedSceneId = Input.LinkedSceneId,
            LinkedCharacterId = Input.LinkedCharacterId,
            LinkedLocationId = Input.LinkedLocationId,
        };
        _db.TimelineEvents.Add(timelineEvent);
        await _db.SaveChangesAsync();

        TempData["Flash"] = $"Added \u201c{timelineEvent.Title}\u201d to the timeline.";
        return RedirectToPage("Index");
    }

    private async Task LoadBookAsync()
    {
        BookId = await _currentBook.GetIdAsync();
        if (BookId is not null)
        {
            BookTitle = await _db.Books.Where(b => b.Id == BookId).Select(b => b.Title).FirstOrDefaultAsync() ?? string.Empty;
        }
    }

    private async Task<int> NextSortOrderAsync(int bookId)
    {
        var max = await _db.TimelineEvents
            .Where(e => e.BookId == bookId)
            .Select(e => (int?)e.SortOrder)
            .MaxAsync();
        return (max ?? 0) + 1;
    }

    private async Task LoadOptionsAsync()
    {
        (Scenes, Characters, Locations) = await TimelineOptions.LoadAsync(_db, BookId!.Value);
    }

    public class TimelineEventInput
    {
        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        [StringLength(100)]
        public string? ChronologicalDate { get; set; }

        public int SortOrder { get; set; }

        public int? LinkedSceneId { get; set; }
        public int? LinkedCharacterId { get; set; }
        public int? LinkedLocationId { get; set; }
    }
}
