using Chronicle.Web.Services;
using Chronicle.Web.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Chronicle.Web.Pages.Scenes;

public class LinksModel : PageModel
{
    private readonly ISceneLinkService _links;

    public LinksModel(ISceneLinkService links)
    {
        _links = links;
    }

    public async Task<IActionResult> OnPostAddAsync(int kind, int sceneId, int bookId, int targetId)
    {
        if (!Enum.IsDefined(typeof(SceneLinkKind), kind))
        {
            return BadRequest();
        }

        await _links.AddAsync((SceneLinkKind)kind, sceneId, targetId);
        return await BodyAsync((SceneLinkKind)kind, sceneId, bookId);
    }

    public async Task<IActionResult> OnPostRemoveAsync(int kind, int sceneId, int bookId, int targetId)
    {
        if (!Enum.IsDefined(typeof(SceneLinkKind), kind))
        {
            return BadRequest();
        }

        await _links.RemoveAsync((SceneLinkKind)kind, sceneId, targetId);
        return await BodyAsync((SceneLinkKind)kind, sceneId, bookId);
    }

    private async Task<IActionResult> BodyAsync(SceneLinkKind kind, int sceneId, int bookId)
    {
        var model = await SceneLinksModel.LoadAsync(_links, kind, sceneId, bookId);
        return Partial("_SceneLinksBody", model);
    }
}
