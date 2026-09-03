namespace Chronicle.Web.Models;

public class Scene : BaseEntity, IWorkspaceScoped
{
    public int WorkspaceId { get; set; }

    public int ChapterId { get; set; }
    public Chapter Chapter { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string? Synopsis { get; set; }
    public string? Content { get; set; }
    public int SortOrder { get; set; }
    public int? WordCountTarget { get; set; }
    public string? PointOfView { get; set; }
    public SceneStatus Status { get; set; } = SceneStatus.Draft;
    public string? TimelinePosition { get; set; }

    public ICollection<Snapshot> Snapshots { get; set; } = new List<Snapshot>();
    public ICollection<SceneTag> SceneTags { get; set; } = new List<SceneTag>();
    public ICollection<PlotThreadScene> PlotThreadScenes { get; set; } = new List<PlotThreadScene>();
    public ICollection<SceneCharacter> SceneCharacters { get; set; } = new List<SceneCharacter>();
    public ICollection<SceneLocation> SceneLocations { get; set; } = new List<SceneLocation>();
    public ICollection<WritingSession> WritingSessions { get; set; } = new List<WritingSession>();
}
