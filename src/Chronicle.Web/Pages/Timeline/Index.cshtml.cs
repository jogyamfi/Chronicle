using Chronicle.Web.Data;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Timeline;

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
    public IReadOnlyList<EventRow> Events { get; private set; } = Array.Empty<EventRow>();

    public async Task<IActionResult> OnGetAsync()
    {
        BookId = await _currentBook.GetIdAsync();
        if (BookId is null)
        {
            return Page();
        }

        BookTitle = await _db.Books.Where(b => b.Id == BookId).Select(b => b.Title).FirstOrDefaultAsync() ?? string.Empty;

        Events = await _db.TimelineEvents
            .Where(e => e.BookId == BookId)
            .OrderBy(e => e.SortOrder)
            .ThenBy(e => e.ChronologicalDate)
            .Select(e => new EventRow
            {
                Id = e.Id,
                Title = e.Title,
                Description = e.Description,
                ChronologicalDate = e.ChronologicalDate,
                SceneId = e.LinkedSceneId,
                SceneTitle = e.LinkedScene != null ? e.LinkedScene.Title : null,
                CharacterId = e.LinkedCharacterId,
                CharacterName = e.LinkedCharacter != null ? e.LinkedCharacter.Name : null,
                LocationId = e.LinkedLocationId,
                LocationName = e.LinkedLocation != null ? e.LinkedLocation.Name : null,
            })
            .ToListAsync();

        return Page();
    }

    public class EventRow
    {
        public int Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public string? Description { get; init; }
        public string? ChronologicalDate { get; init; }
        public int? SceneId { get; init; }
        public string? SceneTitle { get; init; }
        public int? CharacterId { get; init; }
        public string? CharacterName { get; init; }
        public int? LocationId { get; init; }
        public string? LocationName { get; init; }
    }
}
