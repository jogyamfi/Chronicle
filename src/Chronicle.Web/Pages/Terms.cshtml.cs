using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Chronicle.Web.Pages;

[AllowAnonymous]
public class TermsModel : PageModel
{
    // Bump this whenever the terms text changes.
    public DateOnly LastUpdated { get; } = new(2026, 9, 3);

    public void OnGet()
    {
    }
}
