namespace Chronicle.Web.Models;

public class SceneCharacter : IWorkspaceScoped
{
    public int SceneId { get; set; }
    public Scene Scene { get; set; } = null!;

    public int CharacterId { get; set; }
    public Character Character { get; set; } = null!;

    public int WorkspaceId { get; set; }
}
