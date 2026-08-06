namespace Chronicle.Web.Models;

public class PlotThreadScene
{
    public int PlotThreadId { get; set; }
    public PlotThread PlotThread { get; set; } = null!;

    public int SceneId { get; set; }
    public Scene Scene { get; set; } = null!;
}
