namespace Chronicle.Web.Models;

/// <summary>A polymorphic annotation attached to any entity via <see cref="EntityType"/> + <see cref="EntityId"/>.</summary>
public class Note : BaseEntity, IWorkspaceScoped
{
    public int WorkspaceId { get; set; }

    public NoteEntityType EntityType { get; set; }
    public int EntityId { get; set; }
    public string? Content { get; set; }
}
