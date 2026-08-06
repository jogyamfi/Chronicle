namespace Chronicle.Web.Services;

/// <summary>
/// Provider-specific full-text search over Scenes. Returns scene hits with a highlighted title
/// and snippet HTML. One implementation is registered per active database provider.
/// </summary>
public interface ISceneSearchProvider
{
    Task<IReadOnlyList<SceneSearchResult>> SearchScenesAsync(
        int bookId, string rawQuery, IReadOnlyList<string> tokens);
}
