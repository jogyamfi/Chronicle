using System.ComponentModel.DataAnnotations;
using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Characters;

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

    [BindProperty]
    public CharacterInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        await LoadBookAsync();
        if (BookId is null)
        {
            return Page();
        }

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
            return Page();
        }

        var character = new Character
        {
            BookId = BookId.Value,
            Name = Input.Name.Trim(),
            Aliases = string.IsNullOrWhiteSpace(Input.Aliases) ? null : Input.Aliases.Trim(),
            Role = Input.Role,
            Synopsis = string.IsNullOrWhiteSpace(Input.Synopsis) ? null : Input.Synopsis.Trim(),
        };
        _db.Characters.Add(character);
        await _db.SaveChangesAsync();

        TempData["Flash"] = $"Created \u201c{character.Name}\u201d.";
        return RedirectToPage("Edit", new { id = character.Id });
    }

    private async Task LoadBookAsync()
    {
        BookId = await _currentBook.GetIdAsync();
        if (BookId is not null)
        {
            BookTitle = await _db.Books.Where(b => b.Id == BookId).Select(b => b.Title).FirstOrDefaultAsync() ?? string.Empty;
        }
    }

    public class CharacterInput
    {
        [Required]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [StringLength(400)]
        public string? Aliases { get; set; }

        public CharacterRole Role { get; set; } = CharacterRole.Supporting;

        public string? Synopsis { get; set; }
    }
}
