namespace Chronicle.Web.Models;

/// <summary>Tenant boundary that all content (Books and everything under them) is scoped to. v1: one personal workspace per user.</summary>
public class Workspace : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public int CreatedByUserId { get; set; }
    public User CreatedByUser { get; set; } = null!;

    public ICollection<WorkspaceMember> Members { get; set; } = new List<WorkspaceMember>();
}
