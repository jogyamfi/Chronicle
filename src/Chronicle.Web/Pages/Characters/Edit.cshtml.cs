using System.ComponentModel.DataAnnotations;
using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Characters;

public class EditModel : PageModel
{
    private readonly AppDbContext _db;

    public EditModel(AppDbContext db)
    {
        _db = db;
    }

    public int CharacterId { get; private set; }
    public int BookId { get; private set; }
    public string BookTitle { get; private set; } = string.Empty;

    [BindProperty]
    public CharacterInput Input { get; set; } = new();

    public IReadOnlyList<SceneAppearance> Appearances { get; private set; } = Array.Empty<SceneAppearance>();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var character = await _db.Characters.Include(c => c.Book).FirstOrDefaultAsync(c => c.Id == id);
        if (character is null)
        {
            return NotFound();
        }

        SetHeader(character);
        Input = new CharacterInput
        {
            Name = character.Name,
            Aliases = character.Aliases,
            Role = character.Role,
            Synopsis = character.Synopsis,
            Description = character.Description,
            Arc = character.Arc,
        };

        await LoadAppearancesAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var character = await _db.Characters.Include(c => c.Book).FirstOrDefaultAsync(c => c.Id == id);
        if (character is null)
        {
            return NotFound();
        }

        SetHeader(character);

        if (!ModelState.IsValid)
        {
            await LoadAppearancesAsync();
            return Page();
        }

        character.Name = Input.Name.Trim();
        character.Aliases = string.IsNullOrWhiteSpace(Input.Aliases) ? null : Input.Aliases.Trim();
        character.Role = Input.Role;
        character.Synopsis = string.IsNullOrWhiteSpace(Input.Synopsis) ? null : Input.Synopsis.Trim();
        character.Description = Input.Description;
        character.Arc = Input.Arc;
        await _db.SaveChangesAsync();

        TempData["Flash"] = "Character saved.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var character = await _db.Characters.FirstOrDefaultAsync(c => c.Id == id);
        if (character is null)
        {
            return NotFound();
        }

        _db.Characters.Remove(character);
        await _db.SaveChangesAsync();

        TempData["Flash"] = $"Deleted \u201c{character.Name}\u201d.";
        return RedirectToPage("Index");
    }

    private void SetHeader(Character character)
    {
        CharacterId = character.Id;
        BookId = character.BookId;
        BookTitle = character.Book.Title;
    }

    private async Task LoadAppearancesAsync()
    {
        var linkedIds = await _db.SceneCharacters
            .Where(sc => sc.CharacterId == CharacterId)
            .Select(sc => sc.SceneId)
            .ToListAsync();
        var linkedSet = linkedIds.ToHashSet();

        var ordered = await StoryOrder.ForBookAsync(_db, BookId);
        Appearances = ordered
            .Where(s => linkedSet.Contains(s.SceneId))
            .Select(s => new SceneAppearance(s.SceneId, s.SceneTitle, s.ChapterTitle))
            .ToList();
    }

    public record SceneAppearance(int SceneId, string SceneTitle, string ChapterTitle);

    public class CharacterInput
    {
        [Required]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [StringLength(400)]
        public string? Aliases { get; set; }

        public CharacterRole Role { get; set; } = CharacterRole.Supporting;

        public string? Synopsis { get; set; }

        public string? Description { get; set; }

        public string? Arc { get; set; }
    }
}
