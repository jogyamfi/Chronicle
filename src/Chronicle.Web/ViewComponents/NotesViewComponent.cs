using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.ViewComponents;

/// <summary>Renders the polymorphic notes panel (add form + chronological list) for any entity.</summary>
public class NotesViewComponent : ViewComponent
{
    private readonly AppDbContext _db;

    public NotesViewComponent(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IViewComponentResult> InvokeAsync(NoteEntityType entityType, int entityId)
    {
        var model = await NotesPanelModel.LoadAsync(_db, entityType, entityId);
        return View(model);
    }
}

public class NotesPanelModel
{
    public NoteEntityType EntityType { get; init; }
    public int EntityId { get; init; }
    public IReadOnlyList<NoteRow> Notes { get; init; } = Array.Empty<NoteRow>();

    public string ListId => $"notes-list-{(int)EntityType}-{EntityId}";

    public static async Task<NotesPanelModel> LoadAsync(AppDbContext db, NoteEntityType entityType, int entityId)
    {
        var notes = await db.Notes
            .Where(n => n.EntityType == entityType && n.EntityId == entityId)
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new NoteRow
            {
                Id = n.Id,
                Content = n.Content,
                CreatedAt = n.CreatedAt,
            })
            .ToListAsync();

        return new NotesPanelModel
        {
            EntityType = entityType,
            EntityId = entityId,
            Notes = notes,
        };
    }

    public class NoteRow
    {
        public int Id { get; init; }
        public string? Content { get; init; }
        public DateTime CreatedAt { get; init; }
    }
}
