using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Chronicle.Web.Services;

/// <summary>Resolves the signed-in User's local id from the request's ClaimsPrincipal (never the provider's subject id).</summary>
public interface ICurrentUserAccessor
{
    int? UserId { get; }
    bool IsAdmin { get; }
}

public class CurrentUserAccessor : ICurrentUserAccessor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public int? UserId
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(value, out var id) ? id : null;
        }
    }

    public bool IsAdmin => _httpContextAccessor.HttpContext?.User.HasClaim("admin", "true") == true;
}
