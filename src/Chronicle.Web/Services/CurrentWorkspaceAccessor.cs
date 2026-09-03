using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Services;

/// <summary>
/// Resolves and caches the active Workspace (and the caller's Role in it) for the current request,
/// verifying membership against the database. Read via a lazily-resolved AppDbContext (rather than
/// a constructor dependency) because AppDbContext itself depends on this accessor for its global
/// query filter — a constructor-level cycle would otherwise result.
/// </summary>
public interface ICurrentWorkspaceAccessor
{
    int? WorkspaceId { get; }
    WorkspaceRole? Role { get; }
}

public class CurrentWorkspaceAccessor : ICurrentWorkspaceAccessor
{
    public const string CookieName = "CurrentWorkspaceId";

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IServiceProvider _serviceProvider;

    private bool _resolved;
    private int? _workspaceId;
    private WorkspaceRole? _role;

    public CurrentWorkspaceAccessor(
        IHttpContextAccessor httpContextAccessor,
        ICurrentUserAccessor currentUser,
        IServiceProvider serviceProvider)
    {
        _httpContextAccessor = httpContextAccessor;
        _currentUser = currentUser;
        _serviceProvider = serviceProvider;
    }

    public int? WorkspaceId
    {
        get
        {
            Resolve();
            return _workspaceId;
        }
    }

    public WorkspaceRole? Role
    {
        get
        {
            Resolve();
            return _role;
        }
    }

    private void Resolve()
    {
        if (_resolved)
        {
            return;
        }
        _resolved = true;

        var userId = _currentUser.UserId;
        if (userId is null)
        {
            return;
        }

        var db = _serviceProvider.GetRequiredService<AppDbContext>();
        var request = _httpContextAccessor.HttpContext?.Request;
        var cookieId = request is not null && int.TryParse(request.Cookies[CookieName], out var id) ? id : (int?)null;

        var memberships = db.WorkspaceMembers
            .Where(m => m.UserId == userId.Value)
            .Select(m => new { m.WorkspaceId, m.Role })
            .ToList();

        var match = cookieId is int wanted
            ? memberships.FirstOrDefault(m => m.WorkspaceId == wanted)
            : null;
        match ??= memberships.FirstOrDefault();

        if (match is not null)
        {
            _workspaceId = match.WorkspaceId;
            _role = match.Role;
        }
    }
}
