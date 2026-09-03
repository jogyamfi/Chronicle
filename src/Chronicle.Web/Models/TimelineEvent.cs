namespace Chronicle.Web.Models;

public class TimelineEvent : BaseEntity, IWorkspaceScoped
{
    public int WorkspaceId { get; set; }

    public int BookId { get; set; }
    public Book Book { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ChronologicalDate { get; set; }
    public int SortOrder { get; set; }

    public int? LinkedSceneId { get; set; }
    public Scene? LinkedScene { get; set; }

    public int? LinkedCharacterId { get; set; }
    public Character? LinkedCharacter { get; set; }

    public int? LinkedLocationId { get; set; }
    public Location? LinkedLocation { get; set; }
}
