namespace Chronicle.Web.Models;

public class Part : BaseEntity, IWorkspaceScoped
{
    public int WorkspaceId { get; set; }

    public int BookId { get; set; }
    public Book Book { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string? Synopsis { get; set; }
    public int SortOrder { get; set; }
    public WorkStatus Status { get; set; } = WorkStatus.Draft;

    public ICollection<Chapter> Chapters { get; set; } = new List<Chapter>();
}
