using Chronicle.Web.Data;
using Chronicle.Web.Models;
using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Services;

public interface ISnapshotService
{
    /// <summary>Captures the Scene's current content as a new snapshot. Returns null if the Scene is missing.</summary>
    Task<Snapshot?> CreateAsync(int sceneId, string? label = null);

    /// <summary>
    /// Replaces the Scene's content with the snapshot's content, first preserving the current
    /// content as a "Before restore" snapshot. Returns the affected SceneId, or null if missing.
    /// </summary>
    Task<int?> RestoreAsync(int snapshotId);

    /// <summary>Deletes a snapshot. Returns its SceneId, or null if missing.</summary>
    Task<int?> DeleteAsync(int snapshotId);

    /// <summary>Builds a line-by-line side-by-side diff of two content strings.</summary>
    SideBySideDiffModel BuildDiff(string? oldText, string? newText);
}

public class SnapshotService : ISnapshotService
{
    private readonly AppDbContext _db;

    public SnapshotService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Snapshot?> CreateAsync(int sceneId, string? label = null)
    {
        var scene = await _db.Scenes.FirstOrDefaultAsync(s => s.Id == sceneId);
        if (scene is null)
        {
            return null;
        }

        var snapshot = new Snapshot
        {
            SceneId = scene.Id,
            Content = scene.Content,
            Label = string.IsNullOrWhiteSpace(label) ? null : label.Trim(),
            SavedAt = DateTime.Now,
            WordCount = WordCountHelper.Count(scene.Content),
        };

        _db.Snapshots.Add(snapshot);
        await _db.SaveChangesAsync();
        return snapshot;
    }

    public async Task<int?> RestoreAsync(int snapshotId)
    {
        var snapshot = await _db.Snapshots
            .Include(s => s.Scene)
            .FirstOrDefaultAsync(s => s.Id == snapshotId);
        if (snapshot?.Scene is null)
        {
            return null;
        }

        var scene = snapshot.Scene;

        _db.Snapshots.Add(new Snapshot
        {
            SceneId = scene.Id,
            Content = scene.Content,
            Label = "Before restore",
            SavedAt = DateTime.Now,
            WordCount = WordCountHelper.Count(scene.Content),
        });

        scene.Content = snapshot.Content;
        await _db.SaveChangesAsync();
        return scene.Id;
    }

    public async Task<int?> DeleteAsync(int snapshotId)
    {
        var snapshot = await _db.Snapshots.FirstOrDefaultAsync(s => s.Id == snapshotId);
        if (snapshot is null)
        {
            return null;
        }

        var sceneId = snapshot.SceneId;
        _db.Snapshots.Remove(snapshot);
        await _db.SaveChangesAsync();
        return sceneId;
    }

    public SideBySideDiffModel BuildDiff(string? oldText, string? newText)
        => SideBySideDiffBuilder.Diff(oldText ?? string.Empty, newText ?? string.Empty);
}
