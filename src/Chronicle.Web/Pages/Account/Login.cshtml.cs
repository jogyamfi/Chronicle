using System.ComponentModel.DataAnnotations;
using Chronicle.Web.Configuration;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace Chronicle.Web.Pages.Account;

[AllowAnonymous]
public class LoginModel : PageModel
{
    private readonly IAuthenticationSchemeProvider _schemeProvider;
    private readonly ILocalAdminAuthenticator _localAdmin;
    private readonly IUserProvisioningService _provisioning;
    private readonly LocalAdminOptions _localAdminOptions;
    private readonly ILogger<LoginModel> _logger;

    public LoginModel(
        IAuthenticationSchemeProvider schemeProvider,
        ILocalAdminAuthenticator localAdmin,
        IUserProvisioningService provisioning,
        IOptions<Chronicle.Web.Configuration.AuthenticationOptions> options,
        ILogger<LoginModel> logger)
    {
        _schemeProvider = schemeProvider;
        _localAdmin = localAdmin;
        _provisioning = provisioning;
        _localAdminOptions = options.Value.LocalAdmin;
        _logger = logger;
    }

    public string ReturnUrl { get; private set; } = "/";
    public string? Error { get; private set; }
    public IReadOnlyList<AuthenticationScheme> ExternalSchemes { get; private set; } = Array.Empty<AuthenticationScheme>();

    public bool LocalAdminEnabled => _localAdmin.IsEnabled;

    [BindProperty]
    public LocalLoginInput Input { get; set; } = new();

    public async Task OnGetAsync(string? returnUrl = null, string? error = null)
    {
        ReturnUrl = ResolveReturnUrl(returnUrl);
        Error = error is null ? null : "Sign-in failed. Please try again.";
        await LoadSchemesAsync();
    }

    public async Task<IActionResult> OnPostLocalAsync(string? returnUrl = null)
    {
        ReturnUrl = ResolveReturnUrl(returnUrl);
        await LoadSchemesAsync();

        if (!_localAdmin.IsEnabled)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        switch (_localAdmin.Validate(Input.Email, Input.Password))
        {
            case LocalAdminSignInResult.Success:
                // Sign in as the *configured* identity, not whatever was typed in the form.
                var user = await _provisioning.ResolveOrProvisionLocalAdminAsync(
                    _localAdminOptions.Email, _localAdminOptions.DisplayName, HttpContext.RequestAborted);
                _logger.LogInformation("User {UserId} signed in via the local admin credential.", user.Id);
                await UserSignIn.SignInAsync(HttpContext, user);
                return LocalRedirect(ReturnUrl);

            case LocalAdminSignInResult.LockedOut:
                Error = "Too many failed attempts. Please try again later.";
                return Page();

            default:
                // Deliberately does not reveal which of the two was wrong.
                Error = "Incorrect email or password.";
                return Page();
        }
    }

    private string ResolveReturnUrl(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Content("~/");

    private async Task LoadSchemesAsync()
    {
        var schemes = await _schemeProvider.GetAllSchemesAsync();
        ExternalSchemes = schemes
            .Where(s => s.Name != CookieAuthenticationDefaults.AuthenticationScheme
                     && s.Name != AuthenticationSchemes.External)
            .ToList();
    }

    public class LocalLoginInput
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}
