using Chronicle.Tests.Support;
using Chronicle.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Tests.Data;

/// <summary>
/// Proves the Phase 4 tenant boundary: the global query filter, the automatic WorkspaceId stamp,
/// the immutability of that stamp, and the Viewer-role write guard.
/// </summary>
public class WorkspaceScopingTests
{
    [Fact]
    public async Task SaveChanges_StampsWorkspaceId_FromTheActiveWorkspace()
    {
        using var fixture = new SqliteContextFixture();
        await using var db = fixture.CreateContext(workspaceId: 7);

        var book = new Book { Title = "Stamped" };
        db.Books.Add(book);
        await db.SaveChangesAsync();

        Assert.Equal(7, book.WorkspaceId);
    }

    [Fact]
    public async Task QueryFilter_HidesContentBelongingToAnotherWorkspace()
    {
        using var fixture = new SqliteContextFixture();

        await using (var owner = fixture.CreateContext(workspaceId: 1))
        {
            owner.Books.Add(new Book { Title = "Workspace One Book" });
            await owner.SaveChangesAsync();
        }

        await using var intruder = fixture.CreateContext(workspaceId: 2);
        Assert.Empty(await intruder.Books.ToListAsync());
        Assert.Null(await intruder.Books.FirstOrDefaultAsync(b => b.Title == "Workspace One Book"));
    }

    [Fact]
    public async Task QueryFilter_AppliesToJoinEntities_Too()
    {
        using var fixture = new SqliteContextFixture();

        await using (var owner = fixture.CreateContext(workspaceId: 1))
        {
            var book = new Book { Title = "Tagged" };
            owner.Books.Add(book);
            await owner.SaveChangesAsync();

            var chapter = new Chapter { BookId = book.Id, Title = "Chapter" };
            var tag = new Tag { BookId = book.Id, Name = "tense" };
            owner.Chapters.Add(chapter);
            owner.Tags.Add(tag);
            await owner.SaveChangesAsync();

            var scene = new Scene { ChapterId = chapter.Id, Title = "Scene" };
            owner.Scenes.Add(scene);
            await owner.SaveChangesAsync();

            owner.SceneTags.Add(new SceneTag { SceneId = scene.Id, TagId = tag.Id });
            await owner.SaveChangesAsync();

            Assert.Single(await owner.SceneTags.ToListAsync());
        }

        await using var intruder = fixture.CreateContext(workspaceId: 2);
        Assert.Empty(await intruder.SceneTags.ToListAsync());
    }

    [Fact]
    public async Task QueryFilter_FailsClosed_WhenThereIsNoActiveWorkspace()
    {
        using var fixture = new SqliteContextFixture();

        await using (var owner = fixture.CreateContext(workspaceId: 1))
        {
            owner.Books.Add(new Book { Title = "Private" });
            await owner.SaveChangesAsync();
        }

        await using var anonymous = fixture.CreateContext(workspaceId: null, role: null);
        Assert.Empty(await anonymous.Books.ToListAsync());
    }

    [Fact]
    public async Task SaveChanges_IgnoresAttemptsToMoveAnEntityToAnotherWorkspace()
    {
        using var fixture = new SqliteContextFixture();
        int bookId;

        await using (var owner = fixture.CreateContext(workspaceId: 1))
        {
            var book = new Book { Title = "Stays Put" };
            owner.Books.Add(book);
            await owner.SaveChangesAsync();
            bookId = book.Id;

            book.WorkspaceId = 2;
            book.Title = "Renamed";
            await owner.SaveChangesAsync();
        }

        await using var reader = fixture.CreateContext(workspaceId: 1);
        var reloaded = await reader.Books.SingleAsync(b => b.Id == bookId);
        Assert.Equal(1, reloaded.WorkspaceId);
        Assert.Equal("Renamed", reloaded.Title);
    }

    [Fact]
    public async Task SaveChanges_RefusesToInsertContent_WhenThereIsNoActiveWorkspace()
    {
        using var fixture = new SqliteContextFixture();
        await using var anonymous = fixture.CreateContext(workspaceId: null, role: null);

        anonymous.Books.Add(new Book { Title = "Orphan" });

        await Assert.ThrowsAsync<InvalidOperationException>(() => anonymous.SaveChangesAsync());
    }

    [Fact]
    public async Task SaveChanges_RejectsWrites_WhenTheCallerIsOnlyAViewer()
    {
        using var fixture = new SqliteContextFixture();
        await using var viewer = fixture.CreateContext(workspaceId: 1, role: WorkspaceRole.Viewer);

        viewer.Books.Add(new Book { Title = "Should not persist" });

        await Assert.ThrowsAsync<InvalidOperationException>(() => viewer.SaveChangesAsync());
    }

    [Fact]
    public async Task IdentityTables_AreNotWorkspaceScoped()
    {
        using var fixture = new SqliteContextFixture();

        await using (var setup = fixture.CreateContext(workspaceId: 1))
        {
            setup.Users.Add(new User { DisplayName = "Ada", Email = "ada@example.com" });
            await setup.SaveChangesAsync();
        }

        await using var other = fixture.CreateContext(workspaceId: 2);
        Assert.Single(await other.Users.ToListAsync());
    }
}
