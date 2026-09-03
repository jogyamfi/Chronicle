namespace Chronicle.Web.Models;

public class Location : BaseEntity, IWorkspaceScoped
{
    public int WorkspaceId { get; set; }

    public int BookId { get; set; }
    public Book Book { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImagePath { get; set; }

    public ICollection<SceneLocation> SceneLocations { get; set; } = new List<SceneLocation>();
    public ICollection<LocationTag> LocationTags { get; set; } = new List<LocationTag>();
}
