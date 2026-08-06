using Chronicle.Web.Services;
using Chronicle.Web.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Chronicle.Web.Pages.Tags;

public class AssignModel : PageModel
{
    private readonly IEntityTagService _tags;

    public AssignModel(IEntityTagService tags)
    {
        _tags = tags;
    }

    public async Task<IActionResult> OnPostAddAsync(int type, int entityId, int bookId, int tagId)
    {
        if (!Enum.IsDefined(typeof(TagTargetType), type))
        {
            return BadRequest();
        }

        await _tags.AddAsync((TagTargetType)type, entityId, tagId);
        return await BodyAsync((TagTargetType)type, entityId, bookId);
    }

    public async Task<IActionResult> OnPostRemoveAsync(int type, int entityId, int bookId, int tagId)
    {
        if (!Enum.IsDefined(typeof(TagTargetType), type))
        {
            return BadRequest();
        }

        await _tags.RemoveAsync((TagTargetType)type, entityId, tagId);
        return await BodyAsync((TagTargetType)type, entityId, bookId);
    }

    private async Task<IActionResult> BodyAsync(TagTargetType type, int entityId, int bookId)
    {
        var model = await TagEditorModel.LoadAsync(_tags, type, entityId, bookId);
        return Partial("_TagEditorBody", model);
    }
}
