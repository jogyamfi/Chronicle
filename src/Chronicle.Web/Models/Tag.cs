namespace Chronicle.Web.Models;

public class Tag : BaseEntity, IWorkspaceScoped
{
    public int WorkspaceId { get; set; }

    public int BookId { get; set; }
    public Book Book { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string? Color { get; set; }

    public ICollection<SceneTag> SceneTags { get; set; } = new List<SceneTag>();
    public ICollection<ChapterTag> ChapterTags { get; set; } = new List<ChapterTag>();
    public ICollection<CharacterTag> CharacterTags { get; set; } = new List<CharacterTag>();
    public ICollection<LocationTag> LocationTags { get; set; } = new List<LocationTag>();
}
