using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Admin.Users;

[Authorize(Policy = "Admin")]
public class IndexModel : PageModel
{
    private readonly AppDbContext _db;

    public IndexModel(AppDbContext db)
    {
        _db = db;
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
        }

        return RedirectToPage();
    }
}
