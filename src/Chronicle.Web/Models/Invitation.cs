namespace Chronicle.Web.Models;

/// <summary>A pending invite to join a Workspace, or (when WorkspaceId is null) to register at all under InviteOnly mode.</summary>
public class Invitation : BaseEntity
{
    public string Email { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;

    public int? WorkspaceId { get; set; }
    public Workspace? Workspace { get; set; }

    public int CreatedByUserId { get; set; }
    public User CreatedByUser { get; set; } = null!;

    public DateTime ExpiresAt { get; set; }
    public DateTime? AcceptedAt { get; set; }

    public int? AcceptedByUserId { get; set; }
    public User? AcceptedByUser { get; set; }
}
