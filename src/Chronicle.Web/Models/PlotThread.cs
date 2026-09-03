namespace Chronicle.Web.Models;

public class PlotThread : BaseEntity, IWorkspaceScoped
{
    public int WorkspaceId { get; set; }

    public int BookId { get; set; }
    public Book Book { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Color { get; set; }

    public ICollection<PlotThreadScene> PlotThreadScenes { get; set; } = new List<PlotThreadScene>();
}
