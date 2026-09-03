using Chronicle.Web.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Services;

/// <summary>Resolves the active Book from the user-controlled <c>CurrentBookId</c> cookie, validated against the filtered Books set.</summary>
public interface ICurrentBookAccessor
{
    /// <summary>Returns the active Book's id, clearing a stale/foreign cookie and falling back to the first Book by title. Null when the active workspace has no books.</summary>
    Task<int?> GetIdAsync();

    /// <summary>Sets the CurrentBookId cookie after the caller has verified the id belongs to the active workspace.</summary>
    void SetId(int bookId);

    /// <summary>Clears the CurrentBookId cookie.</summary>
    void Clear();
}

public class CurrentBookAccessor : ICurrentBookAccessor
{
    private const string CookieName = "CurrentBookId";

    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentBookAccessor(AppDbContext db, IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<int?> GetIdAsync()
    {
        var context = _httpContextAccessor.HttpContext;
        if (context is not null && int.TryParse(context.Request.Cookies[CookieName], out var id))
        {
            // Books is already scoped by the global query filter, so this also rejects another workspace's id.
            if (await _db.Books.AnyAsync(b => b.Id == id))
            {
                return id;
            }

            context.Response.Cookies.Delete(CookieName);
        }

        return await _db.Books.OrderBy(b => b.Title).Select(b => (int?)b.Id).FirstOrDefaultAsync();
    }

    public void SetId(int bookId) => _httpContextAccessor.HttpContext?.Response.Cookies.Append(CookieName, bookId.ToString(), BuildCookieOptions());

    public void Clear() => _httpContextAccessor.HttpContext?.Response.Cookies.Delete(CookieName);

    private static CookieOptions BuildCookieOptions() => new()
    {
        HttpOnly = true,
        SameSite = SameSiteMode.Lax,
        IsEssential = true,
        Expires = DateTimeOffset.UtcNow.AddYears(1),
    };
}
