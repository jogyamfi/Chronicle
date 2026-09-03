namespace Chronicle.Web.Models;

/// <summary>A person who can sign in via a linked social provider. Never stores a password.</summary>
public class User : BaseEntity
{
    /// <summary>Nullable: some providers (X, some Facebook accounts) never supply an email.</summary>
    public string? Email { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public UserStatus Status { get; set; } = UserStatus.Active;
    public bool IsAdmin { get; set; }
    public DateTime? LastLoginAt { get; set; }

    public ICollection<UserLogin> UserLogins { get; set; } = new List<UserLogin>();
    public ICollection<WorkspaceMember> WorkspaceMembers { get; set; } = new List<WorkspaceMember>();
}
