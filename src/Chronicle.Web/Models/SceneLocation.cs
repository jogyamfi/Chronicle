namespace Chronicle.Web.Models;

public class SceneLocation : IWorkspaceScoped
{
    public int SceneId { get; set; }
    public Scene Scene { get; set; } = null!;

    public int LocationId { get; set; }
    public Location Location { get; set; } = null!;

    public int WorkspaceId { get; set; }
}
