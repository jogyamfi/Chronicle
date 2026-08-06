using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Chronicle.Web.Pages.Notes;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;

    public IndexModel(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> OnPostAddAsync(int entityType, int entityId, string? content)
    {
        if (!Enum.IsDefined(typeof(NoteEntityType), entityType))
        {
            return BadRequest();
        }

        var type = (NoteEntityType)entityType;
        if (!string.IsNullOrWhiteSpace(content))
        {
            _db.Notes.Add(new Note { EntityType = type, EntityId = entityId, Content = content.Trim() });
            await _db.SaveChangesAsync();
        }

        return await ListPartialAsync(type, entityId);
    }

    public async Task<IActionResult> OnPostDeleteAsync(int noteId, int entityType, int entityId)
    {
        if (!Enum.IsDefined(typeof(NoteEntityType), entityType))
        {
            return BadRequest();
        }

        var type = (NoteEntityType)entityType;
        var note = await _db.Notes.FindAsync(noteId);
        if (note is not null && note.EntityType == type && note.EntityId == entityId)
        {
            _db.Notes.Remove(note);
            await _db.SaveChangesAsync();
        }

        return await ListPartialAsync(type, entityId);
    }

    private async Task<IActionResult> ListPartialAsync(NoteEntityType type, int entityId)
    {
        var model = await NotesPanelModel.LoadAsync(_db, type, entityId);
        return Partial("_NotesList", model);
    }
}
