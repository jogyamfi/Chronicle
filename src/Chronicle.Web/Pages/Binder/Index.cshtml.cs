using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Binder;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IBinderService _binder;

    public IndexModel(AppDbContext db, IBinderService binder)
    {
        _db = db;
        _binder = binder;
    }

    // The binder itself lives in the layout sidebar; visiting the page directly returns to the dashboard.
    public IActionResult OnGet() => RedirectToPage("/Index");

    public async Task<IActionResult> OnPostAddPartAsync()
    {
        var bookId = await ResolveBookIdAsync();
        if (bookId is null)
        {
            return await TreeAsync(bookId);
        }

        var next = await NextSortOrderAsync(_db.Parts.Where(p => p.BookId == bookId));
        _db.Parts.Add(new Part { BookId = bookId.Value, Title = "New Part", SortOrder = next });
        await _db.SaveChangesAsync();
        return await TreeAsync(bookId);
    }

    public async Task<IActionResult> OnPostAddChapterAsync(int? partId)
    {
        var bookId = await ResolveBookIdAsync();
        if (bookId is null)
        {
            return await TreeAsync(bookId);
        }

        if (partId is int pid && !await _db.Parts.AnyAsync(p => p.Id == pid && p.BookId == bookId))
        {
            partId = null;
        }

        var siblings = partId is int p
            ? _db.Chapters.Where(c => c.PartId == p)
            : _db.Chapters.Where(c => c.BookId == bookId && c.PartId == null);
        var next = await NextSortOrderAsync(siblings);

        _db.Chapters.Add(new Chapter { BookId = bookId.Value, PartId = partId, Title = "New Chapter", SortOrder = next });
        await _db.SaveChangesAsync();
        return await TreeAsync(bookId);
    }

    public async Task<IActionResult> OnPostAddSceneAsync(int chapterId)
    {
        var bookId = await ResolveBookIdAsync();
        var chapter = await _db.Chapters.FirstOrDefaultAsync(c => c.Id == chapterId && c.BookId == bookId);
        if (chapter is null)
        {
            return await TreeAsync(bookId);
        }

        var next = await NextSortOrderAsync(_db.Scenes.Where(s => s.ChapterId == chapterId));
        _db.Scenes.Add(new Scene { ChapterId = chapterId, Title = "New Scene", SortOrder = next });
        await _db.SaveChangesAsync();
        return await TreeAsync(bookId);
    }

    public async Task<IActionResult> OnPostReorderAsync(string type, int[] ids)
    {
        if (ids is { Length: > 0 })
        {
            switch (type)
            {
                case "part":
                    await ReorderAsync(_db.Parts.Where(p => ids.Contains(p.Id)), ids, e => e.Id, (e, i) => e.SortOrder = i);
                    break;
                case "chapter":
                    await ReorderAsync(_db.Chapters.Where(c => ids.Contains(c.Id)), ids, e => e.Id, (e, i) => e.SortOrder = i);
                    break;
                case "scene":
                    await ReorderAsync(_db.Scenes.Where(s => ids.Contains(s.Id)), ids, e => e.Id, (e, i) => e.SortOrder = i);
                    break;
            }
        }

        return new NoContentResult();
    }

    private async Task ReorderAsync<T>(IQueryable<T> query, int[] orderedIds, Func<T, int> idSelector, Action<T, int> setOrder)
        where T : class
    {
        var items = await query.ToListAsync();
        for (var i = 0; i < orderedIds.Length; i++)
        {
            var match = items.FirstOrDefault(e => idSelector(e) == orderedIds[i]);
            if (match is not null)
            {
                setOrder(match, i);
            }
        }

        await _db.SaveChangesAsync();
    }

    private static async Task<int> NextSortOrderAsync<T>(IQueryable<T> siblings) where T : class
    {
        // Compute next order as max + 1 so new nodes append to the end of their list.
        var max = await siblings
            .Select(e => (int?)EF.Property<int>(e, "SortOrder"))
            .MaxAsync();
        return (max ?? -1) + 1;
    }

    private async Task<int?> ResolveBookIdAsync()
    {
        if (int.TryParse(Request.Cookies["CurrentBookId"], out var id) &&
            await _db.Books.AnyAsync(b => b.Id == id))
        {
            return id;
        }

        return await _db.Books.OrderBy(b => b.Title).Select(b => (int?)b.Id).FirstOrDefaultAsync();
    }

    private async Task<IActionResult> TreeAsync(int? bookId)
    {
        var tree = bookId is int id ? await _binder.BuildTreeAsync(id) : null;
        if (tree is null)
        {
            return Content(
                "<div id=\"app-binder\" class=\"binder\"><p class=\"text-muted small mb-0\">Create a book to start building its structure.</p></div>",
                "text/html");
        }

        return Partial("_BinderTree", tree);
    }
}
