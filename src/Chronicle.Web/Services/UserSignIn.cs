using System.Security.Claims;
using Chronicle.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;

namespace Chronicle.Web.Services;

/// <summary>
/// Issues the application cookie for a resolved local <see cref="User"/>. Shared by the social and
/// break-glass sign-in paths so the claim set (notably the <c>admin</c> claim) can't drift apart.
/// </summary>
public static class UserSignIn
{
    public static Task SignInAsync(HttpContext httpContext, User user)
    {
        // NameIdentifier is deliberately the local User.Id, never the provider's subject id.
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.DisplayName)
        };

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            claims.Add(new Claim(ClaimTypes.Email, user.Email));
        }

        if (user.IsAdmin)
        {
            claims.Add(new Claim("admin", "true"));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }
}
