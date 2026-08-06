using System.ComponentModel.DataAnnotations;
using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Timeline;

public class EditModel : PageModel
{
    private readonly AppDbContext _db;

    public EditModel(AppDbContext db)
    {
        _db = db;
    }

    public int EventId { get; private set; }
    public int BookId { get; private set; }
    public string BookTitle { get; private set; } = string.Empty;

    public IReadOnlyList<SelectListItem> Scenes { get; private set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<SelectListItem> Characters { get; private set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<SelectListItem> Locations { get; private set; } = Array.Empty<SelectListItem>();

    [BindProperty]
    public TimelineEventInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var timelineEvent = await _db.TimelineEvents.Include(e => e.Book).FirstOrDefaultAsync(e => e.Id == id);
        if (timelineEvent is null)
        {
            return NotFound();
        }

        SetHeader(timelineEvent);
        Input = new TimelineEventInput
        {
            Title = timelineEvent.Title,
            Description = timelineEvent.Description,
            ChronologicalDate = timelineEvent.ChronologicalDate,
            SortOrder = timelineEvent.SortOrder,
            LinkedSceneId = timelineEvent.LinkedSceneId,
            LinkedCharacterId = timelineEvent.LinkedCharacterId,
            LinkedLocationId = timelineEvent.LinkedLocationId,
        };

        await LoadOptionsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var timelineEvent = await _db.TimelineEvents.Include(e => e.Book).FirstOrDefaultAsync(e => e.Id == id);
        if (timelineEvent is null)
        {
            return NotFound();
        }

        SetHeader(timelineEvent);

        if (!ModelState.IsValid)
        {
            await LoadOptionsAsync();
            return Page();
        }

        timelineEvent.Title = Input.Title.Trim();
        timelineEvent.Description = string.IsNullOrWhiteSpace(Input.Description) ? null : Input.Description.Trim();
        timelineEvent.ChronologicalDate = string.IsNullOrWhiteSpace(Input.ChronologicalDate) ? null : Input.ChronologicalDate.Trim();
        timelineEvent.SortOrder = Input.SortOrder;
        timelineEvent.LinkedSceneId = Input.LinkedSceneId;
        timelineEvent.LinkedCharacterId = Input.LinkedCharacterId;
        timelineEvent.LinkedLocationId = Input.LinkedLocationId;
        await _db.SaveChangesAsync();

        TempData["Flash"] = "Timeline event saved.";
        return RedirectToPage("Index");
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var timelineEvent = await _db.TimelineEvents.FirstOrDefaultAsync(e => e.Id == id);
        if (timelineEvent is null)
        {
            return NotFound();
        }

        _db.TimelineEvents.Remove(timelineEvent);
        await _db.SaveChangesAsync();

        TempData["Flash"] = $"Deleted \u201c{timelineEvent.Title}\u201d.";
        return RedirectToPage("Index");
    }

    private void SetHeader(TimelineEvent timelineEvent)
    {
        EventId = timelineEvent.Id;
        BookId = timelineEvent.BookId;
        BookTitle = timelineEvent.Book.Title;
    }

    private async Task LoadOptionsAsync()
    {
        (Scenes, Characters, Locations) = await TimelineOptions.LoadAsync(_db, BookId);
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
