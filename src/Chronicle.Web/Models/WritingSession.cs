namespace Chronicle.Web.Models;

/// <summary>Records writing activity per Scene per day; feeds writing statistics.</summary>
public class WritingSession : BaseEntity, IWorkspaceScoped
{
    public int WorkspaceId { get; set; }

    public int SceneId { get; set; }
    public Scene Scene { get; set; } = null!;

    public DateOnly Date { get; set; }
    public int WordsWritten { get; set; }
    public int WordCountAtEnd { get; set; }
}
