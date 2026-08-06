using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Services;

public enum TagTargetType
{
    Scene = 0,
    Chapter = 1,
    Character = 2,
    Location = 3,
}

public record TagRef(int Id, string Name, string? Color);

/// <summary>Applies and reads Tags across the polymorphic join tables (Scene/Chapter/Character/Location).</summary>
public interface IEntityTagService
{
    Task<int?> ResolveBookIdAsync(TagTargetType type, int entityId);
    Task<IReadOnlyList<TagRef>> GetAppliedAsync(TagTargetType type, int entityId);
    Task<IReadOnlyList<TagRef>> GetAvailableAsync(int bookId, TagTargetType type, int entityId);
    Task AddAsync(TagTargetType type, int entityId, int tagId);
    Task RemoveAsync(TagTargetType type, int entityId, int tagId);
}

public class EntityTagService : IEntityTagService
{
    private readonly AppDbContext _db;

    public EntityTagService(AppDbContext db)
    {
        _db = db;
    }

    public Task<int?> ResolveBookIdAsync(TagTargetType type, int entityId) => type switch
    {
        TagTargetType.Scene => _db.Scenes.Where(s => s.Id == entityId).Select(s => (int?)s.Chapter.BookId).FirstOrDefaultAsync(),
        TagTargetType.Chapter => _db.Chapters.Where(c => c.Id == entityId).Select(c => (int?)c.BookId).FirstOrDefaultAsync(),
        TagTargetType.Character => _db.Characters.Where(c => c.Id == entityId).Select(c => (int?)c.BookId).FirstOrDefaultAsync(),
        TagTargetType.Location => _db.Locations.Where(l => l.Id == entityId).Select(l => (int?)l.BookId).FirstOrDefaultAsync(),
        _ => Task.FromResult<int?>(null),
    };

    public async Task<IReadOnlyList<TagRef>> GetAppliedAsync(TagTargetType type, int entityId)
    {
        var query = type switch
        {
            TagTargetType.Scene => _db.SceneTags.Where(x => x.SceneId == entityId).Select(x => x.Tag),
            TagTargetType.Chapter => _db.ChapterTags.Where(x => x.ChapterId == entityId).Select(x => x.Tag),
            TagTargetType.Character => _db.CharacterTags.Where(x => x.CharacterId == entityId).Select(x => x.Tag),
            TagTargetType.Location => _db.LocationTags.Where(x => x.LocationId == entityId).Select(x => x.Tag),
            _ => Enumerable.Empty<Tag>().AsQueryable(),
        };

        return await query
            .OrderBy(t => t.Name)
            .Select(t => new TagRef(t.Id, t.Name, t.Color))
            .ToListAsync();
    }

    public async Task<IReadOnlyList<TagRef>> GetAvailableAsync(int bookId, TagTargetType type, int entityId)
    {
        var appliedIds = (await GetAppliedAsync(type, entityId)).Select(t => t.Id).ToHashSet();
        return await _db.Tags
            .Where(t => t.BookId == bookId && !appliedIds.Contains(t.Id))
            .OrderBy(t => t.Name)
            .Select(t => new TagRef(t.Id, t.Name, t.Color))
            .ToListAsync();
    }

    public async Task AddAsync(TagTargetType type, int entityId, int tagId)
    {
        var bookId = await ResolveBookIdAsync(type, entityId);
        if (bookId is null || !await _db.Tags.AnyAsync(t => t.Id == tagId && t.BookId == bookId))
        {
            return;
        }

        switch (type)
        {
            case TagTargetType.Scene:
                if (!await _db.SceneTags.AnyAsync(x => x.SceneId == entityId && x.TagId == tagId))
                    _db.SceneTags.Add(new SceneTag { SceneId = entityId, TagId = tagId });
                break;
            case TagTargetType.Chapter:
                if (!await _db.ChapterTags.AnyAsync(x => x.ChapterId == entityId && x.TagId == tagId))
                    _db.ChapterTags.Add(new ChapterTag { ChapterId = entityId, TagId = tagId });
                break;
            case TagTargetType.Character:
                if (!await _db.CharacterTags.AnyAsync(x => x.CharacterId == entityId && x.TagId == tagId))
                    _db.CharacterTags.Add(new CharacterTag { CharacterId = entityId, TagId = tagId });
                break;
            case TagTargetType.Location:
                if (!await _db.LocationTags.AnyAsync(x => x.LocationId == entityId && x.TagId == tagId))
                    _db.LocationTags.Add(new LocationTag { LocationId = entityId, TagId = tagId });
                break;
        }

        await _db.SaveChangesAsync();
    }

    public async Task RemoveAsync(TagTargetType type, int entityId, int tagId)
    {
        object? link = type switch
        {
            TagTargetType.Scene => await _db.SceneTags.FirstOrDefaultAsync(x => x.SceneId == entityId && x.TagId == tagId),
            TagTargetType.Chapter => await _db.ChapterTags.FirstOrDefaultAsync(x => x.ChapterId == entityId && x.TagId == tagId),
            TagTargetType.Character => await _db.CharacterTags.FirstOrDefaultAsync(x => x.CharacterId == entityId && x.TagId == tagId),
            TagTargetType.Location => await _db.LocationTags.FirstOrDefaultAsync(x => x.LocationId == entityId && x.TagId == tagId),
            _ => null,
        };

        if (link is not null)
        {
            _db.Remove(link);
            await _db.SaveChangesAsync();
        }
    }
}
