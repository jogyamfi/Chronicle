namespace Chronicle.Web.Models;

public class Character : BaseEntity, IWorkspaceScoped
{
    public int WorkspaceId { get; set; }

    public int BookId { get; set; }
    public Book Book { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string? Aliases { get; set; }
    public CharacterRole Role { get; set; } = CharacterRole.Supporting;
    public string? Synopsis { get; set; }
    public string? Description { get; set; }
    public string? Arc { get; set; }

    public ICollection<SceneCharacter> SceneCharacters { get; set; } = new List<SceneCharacter>();
    public ICollection<CharacterTag> CharacterTags { get; set; } = new List<CharacterTag>();
}
