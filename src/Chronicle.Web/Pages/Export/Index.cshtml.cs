using Chronicle.Web.Data;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Export;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IExportService _export;
    private readonly ICurrentBookAccessor _currentBook;

    public IndexModel(AppDbContext db, IExportService export, ICurrentBookAccessor currentBook)
    {
        _db = db;
        _export = export;
        _currentBook = currentBook;
    }

    public int? BookId { get; private set; }
    public string BookTitle { get; private set; } = string.Empty;

    public List<SelectListItem> Parts { get; private set; } = new();
    public List<SelectListItem> Chapters { get; private set; } = new();

    [BindProperty]
    public ExportScope Scope { get; set; } = ExportScope.Book;

    [BindProperty]
    public int? PartId { get; set; }

    [BindProperty]
    public int? ChapterId { get; set; }

    [BindProperty]
    public ExportFormat Format { get; set; } = ExportFormat.Pdf;

    [BindProperty]
    public bool IncludeSynopsis { get; set; }

    [BindProperty]
    public bool IncludeNotes { get; set; }

    [BindProperty]
    public HeadingStyle HeadingStyle { get; set; } = HeadingStyle.ChapterAndScene;

    public async Task<IActionResult> OnGetAsync()
    {
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadAsync();
        if (BookId is null)
        {
            return Page();
        }

        var request = new ExportRequest
        {
            BookId = BookId.Value,
            Scope = Scope,
            TargetId = Scope switch
            {
                ExportScope.Part => PartId,
                ExportScope.Chapter => ChapterId,
                _ => null
            },
            Format = Format,
            IncludeSynopsis = IncludeSynopsis,
            IncludeNotes = IncludeNotes,
            HeadingStyle = HeadingStyle
        };

        if (Scope == ExportScope.Part && PartId is null)
        {
            ModelState.AddModelError(nameof(PartId), "Select a part to export.");
            return Page();
        }

        if (Scope == ExportScope.Chapter && ChapterId is null)
        {
            ModelState.AddModelError(nameof(ChapterId), "Select a chapter to export.");
            return Page();
        }

        var result = await _export.ExportAsync(request);
        if (result is null)
        {
            ModelState.AddModelError(string.Empty, "Nothing to export for the selected scope.");
            return Page();
        }

        return File(result.Content, result.ContentType, result.FileName);
    }

    private async Task LoadAsync()
    {
        BookId = await _currentBook.GetIdAsync();
        if (BookId is null)
        {
            return;
        }

        BookTitle = await _db.Books.Where(b => b.Id == BookId).Select(b => b.Title).FirstOrDefaultAsync() ?? string.Empty;

        Parts = await _db.Parts.AsNoTracking()
            .Where(p => p.BookId == BookId)
            .OrderBy(p => p.SortOrder)
            .Select(p => new SelectListItem { Value = p.Id.ToString(), Text = p.Title })
            .ToListAsync();

        Chapters = await _db.Chapters.AsNoTracking()
            .Where(c => c.BookId == BookId)
            .OrderBy(c => c.SortOrder)
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Title })
            .ToListAsync();
    }
}
