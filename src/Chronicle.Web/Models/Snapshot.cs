namespace Chronicle.Web.Models;

/// <summary>A point-in-time saved copy of a Scene's content (revision history).</summary>
public class Snapshot : BaseEntity, IWorkspaceScoped
{
    public int WorkspaceId { get; set; }

    public int SceneId { get; set; }
    public Scene Scene { get; set; } = null!;

    public string? Content { get; set; }
    public string? Label { get; set; }
    public DateTime SavedAt { get; set; }
    public int WordCount { get; set; }
}
