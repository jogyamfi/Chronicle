using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Services;

public enum SceneLinkKind
{
    Character = 0,
    Location = 1,
    PlotThread = 2,
}

public record SceneLinkRef(int Id, string Name);

/// <summary>Links Scenes to Characters, Locations, and Plot Threads.</summary>
public interface ISceneLinkService
{
    Task<int?> ResolveBookIdAsync(int sceneId);
    Task<IReadOnlyList<SceneLinkRef>> GetLinkedAsync(SceneLinkKind kind, int sceneId);
    Task<IReadOnlyList<SceneLinkRef>> GetAvailableAsync(int bookId, SceneLinkKind kind, int sceneId);
    Task AddAsync(SceneLinkKind kind, int sceneId, int targetId);
    Task RemoveAsync(SceneLinkKind kind, int sceneId, int targetId);
}

public class SceneLinkService : ISceneLinkService
{
    private readonly AppDbContext _db;

    public SceneLinkService(AppDbContext db)
    {
        _db = db;
    }

    public Task<int?> ResolveBookIdAsync(int sceneId) =>
        _db.Scenes.Where(s => s.Id == sceneId).Select(s => (int?)s.Chapter.BookId).FirstOrDefaultAsync();

    public async Task<IReadOnlyList<SceneLinkRef>> GetLinkedAsync(SceneLinkKind kind, int sceneId)
    {
        var query = kind switch
        {
            SceneLinkKind.Character => _db.SceneCharacters.Where(x => x.SceneId == sceneId)
                .Select(x => new SceneLinkRef(x.CharacterId, x.Character.Name)),
            SceneLinkKind.Location => _db.SceneLocations.Where(x => x.SceneId == sceneId)
                .Select(x => new SceneLinkRef(x.LocationId, x.Location.Name)),
            SceneLinkKind.PlotThread => _db.PlotThreadScenes.Where(x => x.SceneId == sceneId)
                .Select(x => new SceneLinkRef(x.PlotThreadId, x.PlotThread.Name)),
            _ => Enumerable.Empty<SceneLinkRef>().AsQueryable(),
        };

        var list = await query.ToListAsync();
        return list.OrderBy(r => r.Name).ToList();
    }

    public async Task<IReadOnlyList<SceneLinkRef>> GetAvailableAsync(int bookId, SceneLinkKind kind, int sceneId)
    {
        var linkedIds = (await GetLinkedAsync(kind, sceneId)).Select(r => r.Id).ToHashSet();

        var query = kind switch
        {
            SceneLinkKind.Character => _db.Characters.Where(c => c.BookId == bookId).Select(c => new SceneLinkRef(c.Id, c.Name)),
            SceneLinkKind.Location => _db.Locations.Where(l => l.BookId == bookId).Select(l => new SceneLinkRef(l.Id, l.Name)),
            SceneLinkKind.PlotThread => _db.PlotThreads.Where(p => p.BookId == bookId).Select(p => new SceneLinkRef(p.Id, p.Name)),
            _ => Enumerable.Empty<SceneLinkRef>().AsQueryable(),
        };

        var all = await query.ToListAsync();
        return all.Where(r => !linkedIds.Contains(r.Id)).OrderBy(r => r.Name).ToList();
    }

    public async Task AddAsync(SceneLinkKind kind, int sceneId, int targetId)
    {
        var bookId = await ResolveBookIdAsync(sceneId);
        if (bookId is null)
        {
            return;
        }

        switch (kind)
        {
            case SceneLinkKind.Character:
                if (await _db.Characters.AnyAsync(c => c.Id == targetId && c.BookId == bookId) &&
                    !await _db.SceneCharacters.AnyAsync(x => x.SceneId == sceneId && x.CharacterId == targetId))
                    _db.SceneCharacters.Add(new SceneCharacter { SceneId = sceneId, CharacterId = targetId });
                break;
            case SceneLinkKind.Location:
                if (await _db.Locations.AnyAsync(l => l.Id == targetId && l.BookId == bookId) &&
                    !await _db.SceneLocations.AnyAsync(x => x.SceneId == sceneId && x.LocationId == targetId))
                    _db.SceneLocations.Add(new SceneLocation { SceneId = sceneId, LocationId = targetId });
                break;
            case SceneLinkKind.PlotThread:
                if (await _db.PlotThreads.AnyAsync(p => p.Id == targetId && p.BookId == bookId) &&
                    !await _db.PlotThreadScenes.AnyAsync(x => x.SceneId == sceneId && x.PlotThreadId == targetId))
                    _db.PlotThreadScenes.Add(new PlotThreadScene { SceneId = sceneId, PlotThreadId = targetId });
                break;
        }

        await _db.SaveChangesAsync();
    }

    public async Task RemoveAsync(SceneLinkKind kind, int sceneId, int targetId)
    {
        object? link = kind switch
        {
            SceneLinkKind.Character => await _db.SceneCharacters.FirstOrDefaultAsync(x => x.SceneId == sceneId && x.CharacterId == targetId),
            SceneLinkKind.Location => await _db.SceneLocations.FirstOrDefaultAsync(x => x.SceneId == sceneId && x.LocationId == targetId),
            SceneLinkKind.PlotThread => await _db.PlotThreadScenes.FirstOrDefaultAsync(x => x.SceneId == sceneId && x.PlotThreadId == targetId),
            _ => null,
        };

        if (link is not null)
        {
            _db.Remove(link);
            await _db.SaveChangesAsync();
        }
    }
}
