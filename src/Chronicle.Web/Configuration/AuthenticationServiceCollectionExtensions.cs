using AspNet.Security.OAuth.Apple;
using AspNet.Security.OAuth.LinkedIn;
using AspNet.Security.OAuth.Twitter;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Facebook;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.MicrosoftAccount;
using Microsoft.AspNetCore.Http;

namespace Chronicle.Web.Configuration;

public static class AuthenticationServiceCollectionExtensions
{
    public static IServiceCollection AddChronicleAuthentication(
        this IServiceCollection services, IConfiguration configuration)
    {
        var options = new AuthenticationOptions();
        configuration.GetSection(AuthenticationOptions.SectionName).Bind(options);

        var builder = services.AddAuthentication(auth =>
        {
            auth.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            auth.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        });

        builder.AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, cookie =>
        {
            cookie.Cookie.HttpOnly = true;
            cookie.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            cookie.Cookie.SameSite = SameSiteMode.Lax;
            cookie.ExpireTimeSpan = TimeSpan.FromDays(14);
            cookie.SlidingExpiration = true;
            cookie.LoginPath = "/Account/Login";
            cookie.AccessDeniedPath = "/Account/Denied";

            // Plain 302s get swapped into an HTMX partial as-is, replacing content with a full page;
            // HX-Redirect tells htmx to instead navigate the whole browser window.
            cookie.Events.OnRedirectToLogin = context => RedirectAsync(context.Request, context.Response, context.RedirectUri);
            cookie.Events.OnRedirectToAccessDenied = context => RedirectAsync(context.Request, context.Response, context.RedirectUri);
        });

        builder.AddCookie(AuthenticationSchemes.External, cookie =>
        {
            cookie.Cookie.Name = ".Chronicle.External";
            cookie.Cookie.HttpOnly = true;
            cookie.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            cookie.Cookie.SameSite = SameSiteMode.Lax;
            cookie.ExpireTimeSpan = TimeSpan.FromMinutes(15);
        });

        // Each handler is registered only when its ClientId is configured, so a dev machine with
        // one provider set up still boots; the Login page reflects this via the registered scheme list.
        if (options.Providers.TryGetValue("Google", out var google) && !string.IsNullOrWhiteSpace(google.ClientId))
        {
            builder.AddGoogle(o =>
            {
                o.SignInScheme = AuthenticationSchemes.External;
                o.ClientId = google.ClientId!;
                o.ClientSecret = google.ClientSecret ?? string.Empty;
            });
        }

        if (options.Providers.TryGetValue("Microsoft", out var microsoft) && !string.IsNullOrWhiteSpace(microsoft.ClientId))
        {
            builder.AddMicrosoftAccount(o =>
            {
                o.SignInScheme = AuthenticationSchemes.External;
                o.ClientId = microsoft.ClientId!;
                o.ClientSecret = microsoft.ClientSecret ?? string.Empty;
            });
        }

        if (options.Providers.TryGetValue("Facebook", out var facebook) && !string.IsNullOrWhiteSpace(facebook.ClientId))
        {
            builder.AddFacebook(o =>
            {
                o.SignInScheme = AuthenticationSchemes.External;
                o.ClientId = facebook.ClientId!;
                o.ClientSecret = facebook.ClientSecret ?? string.Empty;
            });
        }

        if (options.Providers.TryGetValue("X", out var x) && !string.IsNullOrWhiteSpace(x.ClientId))
        {
            builder.AddTwitter(o =>
            {
                o.SignInScheme = AuthenticationSchemes.External;
                o.ClientId = x.ClientId!;
                o.ClientSecret = x.ClientSecret ?? string.Empty;
            });
        }

        if (options.Providers.TryGetValue("LinkedIn", out var linkedIn) && !string.IsNullOrWhiteSpace(linkedIn.ClientId))
        {
            builder.AddLinkedIn(o =>
            {
                o.SignInScheme = AuthenticationSchemes.External;
                o.ClientId = linkedIn.ClientId!;
                o.ClientSecret = linkedIn.ClientSecret ?? string.Empty;
            });
        }

        var apple = options.Apple;
        if (apple is not null && !string.IsNullOrWhiteSpace(apple.ClientId) && !string.IsNullOrWhiteSpace(apple.TeamId)
            && !string.IsNullOrWhiteSpace(apple.KeyId) && !string.IsNullOrWhiteSpace(apple.PrivateKey))
        {
            builder.AddApple(o =>
            {
                o.SignInScheme = AuthenticationSchemes.External;
                o.ClientId = apple.ClientId!;
                o.TeamId = apple.TeamId!;
                o.KeyId = apple.KeyId!;
                // The handler generates and caches its own ES256 client-secret JWT from this key,
                // regenerating it before ClientSecretExpiresAfter (default 6 months) elapses.
                o.GenerateClientSecret = true;
                o.PrivateKey = (_, _) => Task.FromResult<ReadOnlyMemory<char>>(apple.PrivateKey!.AsMemory());
            });
        }

        return services;
    }

    private static Task RedirectAsync(HttpRequest request, HttpResponse response, string redirectUri)
    {
        if (request.Headers.ContainsKey("HX-Request"))
        {
            response.Headers["HX-Redirect"] = redirectUri;
            response.StatusCode = StatusCodes.Status200OK;
        }
        else
        {
            response.Redirect(redirectUri);
        }

        return Task.CompletedTask;
    }
}
