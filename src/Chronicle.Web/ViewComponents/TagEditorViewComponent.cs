using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Chronicle.Web.ViewComponents;

/// <summary>Renders the tag chip list and an add-tag control for a taggable entity.</summary>
public class TagEditorViewComponent : ViewComponent
{
    private readonly IEntityTagService _tags;

    public TagEditorViewComponent(IEntityTagService tags)
    {
        _tags = tags;
    }

    public async Task<IViewComponentResult> InvokeAsync(TagTargetType type, int entityId, int bookId)
    {
        var model = await TagEditorModel.LoadAsync(_tags, type, entityId, bookId);
        return View(model);
    }
}

public class TagEditorModel
{
    public TagTargetType Type { get; init; }
    public int EntityId { get; init; }
    public int BookId { get; init; }
    public IReadOnlyList<TagRef> Applied { get; init; } = Array.Empty<TagRef>();
    public IReadOnlyList<TagRef> Available { get; init; } = Array.Empty<TagRef>();

    public string ContainerId => $"tag-editor-{(int)Type}-{EntityId}";

    public static async Task<TagEditorModel> LoadAsync(IEntityTagService tags, TagTargetType type, int entityId, int bookId)
    {
        return new TagEditorModel
        {
            Type = type,
            EntityId = entityId,
            BookId = bookId,
            Applied = await tags.GetAppliedAsync(type, entityId),
            Available = await tags.GetAvailableAsync(bookId, type, entityId),
        };
    }
}
