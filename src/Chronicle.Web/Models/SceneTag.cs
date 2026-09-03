namespace Chronicle.Web.Models;

public class SceneTag : IWorkspaceScoped
{
    public int SceneId { get; set; }
    public Scene Scene { get; set; } = null!;

    public int TagId { get; set; }
    public Tag Tag { get; set; } = null!;

    public int WorkspaceId { get; set; }
}
