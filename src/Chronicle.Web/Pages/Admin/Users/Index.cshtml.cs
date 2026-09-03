using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Admin.Users;

[Authorize(Policy = "Admin")]
public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(AppDbContext db, ICurrentUserAccessor currentUser, ILogger<IndexModel> logger)
    {
        _db = db;
        _currentUser = currentUser;
        _logger = logger;
    }

    public IReadOnlyList<User> UsersList { get; private set; } = Array.Empty<User>();

    public async Task OnGetAsync()
    {
        UsersList = await _db.Users.OrderBy(u => u.DisplayName).ToListAsync();
    }

    public async Task<IActionResult> OnPostApproveAsync(int id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is not null && user.Status == UserStatus.PendingApproval)
        {
            user.Status = UserStatus.Active;
            await _db.SaveChangesAsync();
            _logger.LogInformation("Admin {AdminUserId} approved user {UserId}.", _currentUser.UserId, id);
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDisableAsync(int id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is not null)
        {
            user.Status = UserStatus.Disabled;
            await _db.SaveChangesAsync();
            _logger.LogInformation("Admin {AdminUserId} disabled user {UserId}.", _currentUser.UserId, id);
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEnableAsync(int id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is not null && user.Status == UserStatus.Disabled)
        {
            user.Status = UserStatus.Active;
            await _db.SaveChangesAsync();
            _logger.LogInformation("Admin {AdminUserId} re-enabled user {UserId}.", _currentUser.UserId, id);
        }

        return RedirectToPage();
    }
}
