namespace Chronicle.Web.Models;

/// <summary>Grants a User a Role within a Workspace. v1 always creates exactly one Owner membership per Workspace.</summary>
public class WorkspaceMember : BaseEntity
{
    public int WorkspaceId { get; set; }
    public Workspace Workspace { get; set; } = null!;

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public WorkspaceRole Role { get; set; } = WorkspaceRole.Owner;
    public DateTime JoinedAt { get; set; }
}
