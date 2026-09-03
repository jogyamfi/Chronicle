using Chronicle.Tests.Support;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Tests.Services;

public class SnapshotServiceTests
{
    private static async Task<(int BookId, int ChapterId, int SceneId)> SeedSceneAsync(SqliteContextFixture fixture, string? content)
    {
        await using var db = fixture.CreateContext();
        var book = new Book { Title = "Book" };
        db.Books.Add(book);
        await db.SaveChangesAsync();

        var chapter = new Chapter { BookId = book.Id, Title = "Chapter", SortOrder = 0 };
        db.Chapters.Add(chapter);
        await db.SaveChangesAsync();

        var scene = new Scene { ChapterId = chapter.Id, Title = "Scene", SortOrder = 0, Content = content };
        db.Scenes.Add(scene);
        await db.SaveChangesAsync();

        return (book.Id, chapter.Id, scene.Id);
    }

    [Fact]
    public async Task CreateAsync_ReturnsNull_WhenSceneMissing()
    {
        using var fixture = new SqliteContextFixture();
        await using var db = fixture.CreateContext();
        var sut = new SnapshotService(db);

        var result = await sut.CreateAsync(sceneId: 999);

        Assert.Null(result);
    }

    [Fact]
    public async Task CreateAsync_CapturesCurrentSceneContent_AndWordCount()
    {
        using var fixture = new SqliteContextFixture();
        var (_, _, sceneId) = await SeedSceneAsync(fixture, "one two three four");

        await using var db = fixture.CreateContext();
        var sut = new SnapshotService(db);

        var snapshot = await sut.CreateAsync(sceneId, label: "  Draft 1  ");

        Assert.NotNull(snapshot);
        Assert.Equal(sceneId, snapshot!.SceneId);
        Assert.Equal("one two three four", snapshot.Content);
        Assert.Equal(4, snapshot.WordCount);
        Assert.Equal("Draft 1", snapshot.Label);

        await using var verifyDb = fixture.CreateContext();
        Assert.Single(verifyDb.Snapshots.Where(s => s.SceneId == sceneId));
    }

    [Fact]
    public async Task RestoreAsync_ReturnsNull_WhenSnapshotMissing()
    {
        using var fixture = new SqliteContextFixture();
        await using var db = fixture.CreateContext();
        var sut = new SnapshotService(db);

        var result = await sut.RestoreAsync(snapshotId: 999);

        Assert.Null(result);
    }

    [Fact]
    public async Task RestoreAsync_ReplacesSceneContent_AndPreservesPriorContentAsBeforeRestoreSnapshot()
    {
        using var fixture = new SqliteContextFixture();
        var (_, _, sceneId) = await SeedSceneAsync(fixture, "current content");

        int snapshotId;
        await using (var db = fixture.CreateContext())
        {
            var sut = new SnapshotService(db);
            var snapshot = await sut.CreateAsync(sceneId, "Old version");
            snapshotId = snapshot!.Id;
        }

        // Change the scene's content after the snapshot was taken.
        await using (var db = fixture.CreateContext())
        {
            var scene = await db.Scenes.SingleAsync(s => s.Id == sceneId);
            scene.Content = "newer content";
            await db.SaveChangesAsync();
        }

        await using (var db = fixture.CreateContext())
        {
            var sut = new SnapshotService(db);
            var affectedSceneId = await sut.RestoreAsync(snapshotId);

            Assert.Equal(sceneId, affectedSceneId);
        }

        await using var verifyDb = fixture.CreateContext();
        var restoredScene = await verifyDb.Scenes.SingleAsync(s => s.Id == sceneId);
        Assert.Equal("current content", restoredScene.Content);

        var beforeRestore = await verifyDb.Snapshots.SingleAsync(s => s.Label == "Before restore");
        Assert.Equal("newer content", beforeRestore.Content);

        Assert.Equal(2, await verifyDb.Snapshots.CountAsync(s => s.SceneId == sceneId));
    }

    [Fact]
    public async Task DeleteAsync_ReturnsNull_WhenSnapshotMissing()
    {
        using var fixture = new SqliteContextFixture();
        await using var db = fixture.CreateContext();
        var sut = new SnapshotService(db);

        var result = await sut.DeleteAsync(snapshotId: 999);

        Assert.Null(result);
    }

    [Fact]
    public async Task DeleteAsync_RemovesSnapshot_AndReturnsItsSceneId()
    {
        using var fixture = new SqliteContextFixture();
        var (_, _, sceneId) = await SeedSceneAsync(fixture, "content");

        int snapshotId;
        await using (var db = fixture.CreateContext())
        {
            var sut = new SnapshotService(db);
            var snapshot = await sut.CreateAsync(sceneId);
            snapshotId = snapshot!.Id;
        }

        await using (var db = fixture.CreateContext())
        {
            var sut = new SnapshotService(db);
            var affectedSceneId = await sut.DeleteAsync(snapshotId);

            Assert.Equal(sceneId, affectedSceneId);
        }

        await using var verifyDb = fixture.CreateContext();
        Assert.False(await verifyDb.Snapshots.AnyAsync(s => s.Id == snapshotId));
    }

    [Fact]
    public void BuildDiff_ProducesLineByLineComparison_OfOldAndNewText()
    {
        using var fixture = new SqliteContextFixture();
        using var db = fixture.CreateContext();
        var sut = new SnapshotService(db);

        var diff = sut.BuildDiff("line one\nline two", "line one\nline TWO changed");

        Assert.Equal(2, diff.OldText.Lines.Count);
        Assert.Equal(2, diff.NewText.Lines.Count);
        Assert.False(diff.OldText.Lines[1].Type == DiffPlex.DiffBuilder.Model.ChangeType.Unchanged
            && diff.NewText.Lines[1].Type == DiffPlex.DiffBuilder.Model.ChangeType.Unchanged);
    }
}
