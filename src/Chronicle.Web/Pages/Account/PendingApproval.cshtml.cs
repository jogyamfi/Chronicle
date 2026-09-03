using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Chronicle.Web.Pages.Account;

[AllowAnonymous]
public class PendingApprovalModel : PageModel
{
    public void OnGet()
    {
    }
}
