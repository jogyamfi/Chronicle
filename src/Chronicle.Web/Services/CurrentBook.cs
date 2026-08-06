using Chronicle.Web.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Services;

/// <summary>Resolves the active Book from the <c>CurrentBookId</c> cookie, falling back to the first Book.</summary>
public static class CurrentBook
{
    public static int? ReadCookieId(HttpRequest request) =>
        int.TryParse(request.Cookies["CurrentBookId"], out var id) ? id : null;

    /// <summary>Returns the active Book's id, or null when no books exist.</summary>
    public static async Task<int?> ResolveIdAsync(AppDbContext db, HttpRequest request)
    {
        var cookieId = ReadCookieId(request);
        if (cookieId is int id && await db.Books.AnyAsync(b => b.Id == id))
        {
            return id;
        }

        return await db.Books.OrderBy(b => b.Title).Select(b => (int?)b.Id).FirstOrDefaultAsync();
    }
}
