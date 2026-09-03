namespace Chronicle.Web.Models;

public class Chapter : BaseEntity, IWorkspaceScoped
{
    public int WorkspaceId { get; set; }

    public int? PartId { get; set; }
    public Part? Part { get; set; }

    public int BookId { get; set; }
    public Book Book { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string? Synopsis { get; set; }
    public int SortOrder { get; set; }
    public int? WordCountTarget { get; set; }
    public WorkStatus Status { get; set; } = WorkStatus.Draft;

    public ICollection<Scene> Scenes { get; set; } = new List<Scene>();
    public ICollection<ChapterTag> ChapterTags { get; set; } = new List<ChapterTag>();
}
