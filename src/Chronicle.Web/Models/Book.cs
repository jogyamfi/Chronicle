namespace Chronicle.Web.Models;

public class Book : BaseEntity, IWorkspaceScoped
{
    public int WorkspaceId { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public string? Description { get; set; }
    public string? CoverImagePath { get; set; }
    public string? Genre { get; set; }
    public int? WordCountTarget { get; set; }

    public ICollection<Part> Parts { get; set; } = new List<Part>();
    public ICollection<Chapter> Chapters { get; set; } = new List<Chapter>();
    public ICollection<Character> Characters { get; set; } = new List<Character>();
    public ICollection<Location> Locations { get; set; } = new List<Location>();
    public ICollection<TimelineEvent> TimelineEvents { get; set; } = new List<TimelineEvent>();
    public ICollection<Tag> Tags { get; set; } = new List<Tag>();
    public ICollection<PlotThread> PlotThreads { get; set; } = new List<PlotThread>();
}
