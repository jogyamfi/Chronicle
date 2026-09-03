using Chronicle.Web.Configuration;
using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Account;

public class ManageModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IAuthenticationSchemeProvider _schemeProvider;

    public ManageModel(AppDbContext db, ICurrentUserAccessor currentUser, IAuthenticationSchemeProvider schemeProvider)
    {
        _db = db;
        _currentUser = currentUser;
        _schemeProvider = schemeProvider;
    }

    public User? Account { get; private set; }
    public IReadOnlyList<UserLogin> Logins { get; private set; } = Array.Empty<UserLogin>();
    public IReadOnlyList<AuthenticationScheme> LinkableSchemes { get; private set; } = Array.Empty<AuthenticationScheme>();

    [BindProperty]
    public string DisplayName { get; set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync()
    {
        if (await LoadAsync() is { } notFound)
        {
            return notFound;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostUpdateProfileAsync()
    {
        var userId = _currentUser.UserId;
        if (userId is null)
        {
            return RedirectToPage("./Login");
        }

        var trimmed = (DisplayName ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            ModelState.AddModelError(nameof(DisplayName), "Display name is required.");
            await LoadAsync();
            return Page();
        }

        var account = await _db.Users.FindAsync(new object?[] { userId.Value }, HttpContext.RequestAborted);
        if (account is null)
        {
            return RedirectToPage("./Login");
        }

        account.DisplayName = trimmed;
        await _db.SaveChangesAsync();

        TempData["Flash"] = "Profile updated.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUnlinkAsync(int loginId)
    {
        var userId = _currentUser.UserId;
        if (userId is null)
        {
            return RedirectToPage("./Login");
        }

        var totalLogins = await _db.UserLogins.CountAsync(l => l.UserId == userId);
        if (totalLogins <= 1)
        {
            TempData["Flash"] = "You can't unlink your only sign-in method.";
            return RedirectToPage();
        }

        var login = await _db.UserLogins.FirstOrDefaultAsync(l => l.Id == loginId && l.UserId == userId);
        if (login is not null)
        {
            _db.UserLogins.Remove(login);
            await _db.SaveChangesAsync();
            TempData["Flash"] = $"Unlinked {login.Provider}.";
        }

        return RedirectToPage();
    }

    private async Task<IActionResult?> LoadAsync()
    {
        var userId = _currentUser.UserId;
        if (userId is null)
        {
            return RedirectToPage("./Login");
        }

        Account = await _db.Users.FindAsync(new object?[] { userId.Value }, HttpContext.RequestAborted);
        if (Account is null)
        {
            return RedirectToPage("./Login");
        }

        if (string.IsNullOrEmpty(DisplayName))
        {
            DisplayName = Account.DisplayName;
        }

        Logins = await _db.UserLogins
            .Where(l => l.UserId == userId)
            .OrderBy(l => l.Provider)
            .ToListAsync();

        var linkedProviders = Logins.Select(l => l.Provider).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var schemes = await _schemeProvider.GetAllSchemesAsync();
        LinkableSchemes = schemes
            .Where(s => s.Name != CookieAuthenticationDefaults.AuthenticationScheme
                     && s.Name != AuthenticationSchemes.External
                     && !linkedProviders.Contains(s.Name))
            .ToList();

        return null;
    }
}
