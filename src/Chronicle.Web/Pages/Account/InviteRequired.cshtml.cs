using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Chronicle.Web.Pages.Account;

[AllowAnonymous]
public class InviteRequiredModel : PageModel
{
    public void OnGet()
    {
    }
}
