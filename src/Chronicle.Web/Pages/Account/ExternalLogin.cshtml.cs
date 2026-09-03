using System.Security.Claims;
using Chronicle.Web.Configuration;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Chronicle.Web.Pages.Account;

/// <summary>
/// Challenges the chosen provider, then (on callback) reads the raw external claims from the
/// temporary external cookie and hands them to IUserProvisioningService, which looks up or creates
/// the local User + Workspace, enforces RegistrationMode / AllowedEmailDomains, and reports whether
/// sign-in should proceed. Also handles linking an additional provider to an already-signed-in user
/// (see OnPostLink), which reuses the same challenge/callback but skips provisioning entirely.
/// </summary>
[AllowAnonymous]
public class ExternalLoginModel : PageModel
{
    private readonly IUserProvisioningService _provisioning;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly ILogger<ExternalLoginModel> _logger;

    public ExternalLoginModel(IUserProvisioningService provisioning, ICurrentUserAccessor currentUser, ILogger<ExternalLoginModel> logger)
    {
        _provisioning = provisioning;
        _currentUser = currentUser;
        _logger = logger;
    }

    public IActionResult OnPost(string provider, string? returnUrl = null)
    {
        var redirectUrl = Url.Page("./ExternalLogin", pageHandler: "Callback", values: new { returnUrl });
        var properties = new AuthenticationProperties { RedirectUri = redirectUrl };
        properties.Items["LoginProvider"] = provider;
        return Challenge(properties, provider);
    }

    /// <summary>Links an additional provider to the currently signed-in user instead of signing anyone in.</summary>
    public IActionResult OnPostLink(string provider, string? returnUrl = null)
    {
        var userId = _currentUser.UserId;
        if (userId is null)
        {
            return RedirectToPage("./Login");
        }

        var redirectUrl = Url.Page("./ExternalLogin", pageHandler: "Callback", values: new { returnUrl });
        var properties = new AuthenticationProperties { RedirectUri = redirectUrl };
        properties.Items["LoginProvider"] = provider;
        properties.Items["LinkUserId"] = userId.Value.ToString();
        return Challenge(properties, provider);
    }

    public async Task<IActionResult> OnGetCallbackAsync(string? returnUrl = null)
    {
        var result = await HttpContext.AuthenticateAsync(AuthenticationSchemes.External);
        await HttpContext.SignOutAsync(AuthenticationSchemes.External);

        var providerKey = result.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!result.Succeeded || result.Principal is null || string.IsNullOrEmpty(providerKey))
        {
            _logger.LogWarning("External sign-in callback failed or returned no principal.");
            return RedirectToPage("./Login", new { error = "external_login_failed" });
        }

        var provider = "Unknown";
        if (result.Properties?.Items.TryGetValue("LoginProvider", out var loginProvider) == true && loginProvider is not null)
        {
            provider = loginProvider;
        }
        var email = result.Principal.FindFirstValue(ClaimTypes.Email);
        var name = result.Principal.FindFirstValue(ClaimTypes.Name);
        var avatarUrl = result.Principal.Claims.FirstOrDefault(c => c.Type.Contains("picture", StringComparison.OrdinalIgnoreCase))?.Value;

        // Providers that emit email_verified must be believed when it says false; the ones that omit
        // it are vetted by the trusted-provider list inside IUserProvisioningService instead.
        var emailVerifiedClaim = result.Principal.FindFirstValue("email_verified");
        var emailVerified = !string.IsNullOrWhiteSpace(email)
            && !string.Equals(emailVerifiedClaim, "false", StringComparison.OrdinalIgnoreCase);

        var info = new ExternalLoginInfo(
            Provider: provider,
            ProviderKey: providerKey,
            Email: email,
            EmailVerified: emailVerified,
            DisplayName: name ?? string.Empty,
            AvatarUrl: avatarUrl);

        if (result.Properties?.Items.TryGetValue("LinkUserId", out var linkUserIdRaw) == true
            && int.TryParse(linkUserIdRaw, out var linkUserId))
        {
            var linkResult = await _provisioning.LinkProviderAsync(linkUserId, info, HttpContext.RequestAborted);
            _logger.LogInformation("Account linking for user {UserId} with provider {Provider}: {Result}.", linkUserId, provider, linkResult);
            TempData["Flash"] = linkResult switch
            {
                LinkProviderResult.Linked => $"Linked your {provider} account.",
                LinkProviderResult.AlreadyLinkedToYou => $"Your {provider} account was already linked.",
                _ => $"That {provider} account is already linked to a different Chronicle account."
            };
            return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/Account/Manage");
        }

        var provisioningResult = await _provisioning.ResolveOrProvisionAsync(info, HttpContext.RequestAborted);

        switch (provisioningResult)
        {
            case ProvisioningResult.SignedIn signedIn:
                _logger.LogInformation("User {UserId} signed in via {Provider}.", signedIn.User.Id, provider);
                await UserSignIn.SignInAsync(HttpContext, signedIn.User);
                return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "~/");

            case ProvisioningResult.PendingApproval:
                _logger.LogInformation("Provisioning via {Provider} resulted in PendingApproval.", provider);
                return RedirectToPage("./PendingApproval");

            case ProvisioningResult.Rejected rejected:
                _logger.LogWarning("Provisioning via {Provider} rejected: {Reason}.", provider, rejected.Reason);
                return rejected.Reason switch
                {
                    ProvisioningRejectionReason.InviteRequired => RedirectToPage("./InviteRequired"),
                    ProvisioningRejectionReason.RegistrationClosed => RedirectToPage("./RegistrationClosed"),
                    _ => RedirectToPage("./Denied")
                };

            default:
                return RedirectToPage("./Login", new { error = "external_login_failed" });
        }
    }
}
