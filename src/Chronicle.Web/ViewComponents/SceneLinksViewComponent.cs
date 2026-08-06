using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Chronicle.Web.ViewComponents;

/// <summary>Renders a linked-entity chip list and add control for a Scene (characters/locations/threads).</summary>
public class SceneLinksViewComponent : ViewComponent
{
    private readonly ISceneLinkService _links;

    public SceneLinksViewComponent(ISceneLinkService links)
    {
        _links = links;
    }

    public async Task<IViewComponentResult> InvokeAsync(SceneLinkKind kind, int sceneId, int bookId)
    {
        var model = await SceneLinksModel.LoadAsync(_links, kind, sceneId, bookId);
        return View(model);
    }
}

public class SceneLinksModel
{
    public SceneLinkKind Kind { get; init; }
    public int SceneId { get; init; }
    public int BookId { get; init; }
    public IReadOnlyList<SceneLinkRef> Linked { get; init; } = Array.Empty<SceneLinkRef>();
    public IReadOnlyList<SceneLinkRef> Available { get; init; } = Array.Empty<SceneLinkRef>();

    public string ContainerId => $"scene-links-{(int)Kind}-{SceneId}";

    public string AddPlaceholder => Kind switch
    {
        SceneLinkKind.Character => "Add a character\u2026",
        SceneLinkKind.Location => "Add a location\u2026",
        SceneLinkKind.PlotThread => "Add a plot thread\u2026",
        _ => "Add\u2026",
    };

    public static async Task<SceneLinksModel> LoadAsync(ISceneLinkService links, SceneLinkKind kind, int sceneId, int bookId)
    {
        return new SceneLinksModel
        {
            Kind = kind,
            SceneId = sceneId,
            BookId = bookId,
            Linked = await links.GetLinkedAsync(kind, sceneId),
            Available = await links.GetAvailableAsync(bookId, kind, sceneId),
        };
    }
}
