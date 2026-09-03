using System.IO.Compression;
using Chronicle.Web.Data;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Account;

public class DeleteModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IExportService _export;
    private readonly IAccountDeletionService _deletion;

    public DeleteModel(AppDbContext db, ICurrentUserAccessor currentUser, IExportService export, IAccountDeletionService deletion)
    {
        _db = db;
        _currentUser = currentUser;
        _export = export;
        _deletion = deletion;
    }

    public IReadOnlyList<WorkspaceSummary> SoleWorkspaces { get; private set; } = Array.Empty<WorkspaceSummary>();

    [BindProperty]
    public bool ConfirmUnderstand { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var userId = _currentUser.UserId;
        if (userId is null)
        {
            return RedirectToPage("./Login");
        }

        await LoadAsync(userId.Value);
        return Page();
    }

    public async Task<IActionResult> OnGetExportAsync()
    {
        var userId = _currentUser.UserId;
        if (userId is null)
        {
            return RedirectToPage("./Login");
        }

        var workspaceIds = await SoleWorkspaceIdsAsync(userId.Value);
        if (workspaceIds.Count == 0)
        {
            return RedirectToPage();
        }

        using var outer = new MemoryStream();
        using (var archive = new ZipArchive(outer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var workspaceId in workspaceIds)
            {
                // IgnoreQueryFilters: workspaceId is independently verified via WorkspaceMembers above,
                // not the ambient active-workspace accessor, so this deliberately reads across workspaces.
                var books = await _db.Books.IgnoreQueryFilters()
                    .Where(b => b.WorkspaceId == workspaceId)
                    .Select(b => new { b.Id, b.Title })
                    .ToListAsync();

                foreach (var book in books)
                {
                    var result = await _export.ExportAsync(new ExportRequest
                    {
                        BookId = book.Id,
                        Scope = ExportScope.Book,
                        Format = ExportFormat.Markdown,
                        IncludeSynopsis = true,
                        IncludeNotes = true
                    });
                    if (result is null)
                    {
                        continue;
                    }

                    var entry = archive.CreateEntry($"{ExportService.Sanitize(book.Title)}.zip", CompressionLevel.NoCompression);
                    await using var entryStream = entry.Open();
                    await entryStream.WriteAsync(result.Content);
                }
            }
        }

        return File(outer.ToArray(), "application/zip", "chronicle-export-before-delete.zip");
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var userId = _currentUser.UserId;
        if (userId is null)
        {
            return RedirectToPage("./Login");
        }

        if (!ConfirmUnderstand)
        {
            ModelState.AddModelError(nameof(ConfirmUnderstand), "Please confirm you understand this can't be undone.");
            await LoadAsync(userId.Value);
            return Page();
        }

        await _deletion.DeleteAsync(userId.Value, HttpContext.RequestAborted);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToPage("/Index");
    }

    private async Task LoadAsync(int userId)
    {
        var summaries = new List<WorkspaceSummary>();
        foreach (var workspaceId in await SoleWorkspaceIdsAsync(userId))
        {
            var name = await _db.Workspaces.Where(w => w.Id == workspaceId).Select(w => w.Name).FirstAsync();
            var bookCount = await _db.Books.IgnoreQueryFilters().CountAsync(b => b.WorkspaceId == workspaceId);
            summaries.Add(new WorkspaceSummary(name, bookCount));
        }

        SoleWorkspaces = summaries;
    }

    private async Task<List<int>> SoleWorkspaceIdsAsync(int userId)
    {
        var memberships = await _db.WorkspaceMembers
            .Where(m => m.UserId == userId)
            .Select(m => m.WorkspaceId)
            .ToListAsync();

        var sole = new List<int>();
        foreach (var workspaceId in memberships)
        {
            var memberCount = await _db.WorkspaceMembers.CountAsync(m => m.WorkspaceId == workspaceId);
            if (memberCount == 1)
            {
                sole.Add(workspaceId);
            }
        }

        return sole;
    }

    public record WorkspaceSummary(string Name, int BookCount);
}
