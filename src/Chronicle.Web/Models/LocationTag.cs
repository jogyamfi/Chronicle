namespace Chronicle.Web.Models;

public class LocationTag : IWorkspaceScoped
{
    public int LocationId { get; set; }
    public Location Location { get; set; } = null!;

    public int TagId { get; set; }
    public Tag Tag { get; set; } = null!;

    public int WorkspaceId { get; set; }
}
