namespace Chronicle.Web.Models;

/// <summary>
/// Implemented by every entity that belongs to exactly one Workspace and must be covered by the
/// global query filter in AppDbContext. Excludes User, UserLogin, Workspace, WorkspaceMember and
/// Invitation, which are global rather than workspace-scoped.
/// </summary>
public interface IWorkspaceScoped
{
    int WorkspaceId { get; set; }
}
