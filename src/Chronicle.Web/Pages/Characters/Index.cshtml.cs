using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Characters;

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
    public IReadOnlyList<CharacterRow> Characters { get; private set; } = Array.Empty<CharacterRow>();

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    [BindProperty(SupportsGet = true)]
    public CharacterRole? Role { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        BookId = await _currentBook.GetIdAsync();
        if (BookId is null)
        {
            return Page();
        }

        BookTitle = await _db.Books.Where(b => b.Id == BookId).Select(b => b.Title).FirstOrDefaultAsync() ?? string.Empty;

        var query = _db.Characters.Where(c => c.BookId == BookId);
        if (Role is CharacterRole role)
        {
            query = query.Where(c => c.Role == role);
        }
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim();
            query = query.Where(c => c.Name.Contains(term) || (c.Aliases != null && c.Aliases.Contains(term)));
        }

        Characters = await query
            .OrderBy(c => c.Name)
            .Select(c => new CharacterRow
            {
                Id = c.Id,
                Name = c.Name,
                Aliases = c.Aliases,
                Role = c.Role,
                Synopsis = c.Synopsis,
                SceneCount = c.SceneCharacters.Count,
            })
            .ToListAsync();

        return Page();
    }

    public class CharacterRow
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string? Aliases { get; init; }
        public CharacterRole Role { get; init; }
        public string? Synopsis { get; init; }
        public int SceneCount { get; init; }
    }
}
