namespace Chronicle.Web.Models;

public class PlotThreadScene : IWorkspaceScoped
{
    public int PlotThreadId { get; set; }
    public PlotThread PlotThread { get; set; } = null!;

    public int SceneId { get; set; }
    public Scene Scene { get; set; } = null!;

    public int WorkspaceId { get; set; }
}
