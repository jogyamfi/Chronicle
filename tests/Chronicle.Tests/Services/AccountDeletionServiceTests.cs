using Chronicle.Tests.Support;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Tests.Services;

public class AccountDeletionServiceTests
{
    [Fact]
    public async Task DeleteAsync_RemovesTheUser_AndEverythingInAWorkspaceTheySolelyOwn()
    {
        using var fixture = new SqliteContextFixture();
        int userId, workspaceId, bookId;

        await using (var db = fixture.CreateContext(workspaceId: 1))
        {
            var user = new User { DisplayName = "Ada", Email = "ada@example.com" };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            userId = user.Id;

            var workspace = new Workspace { Name = "Ada's Workspace", CreatedByUserId = userId };
            db.Workspaces.Add(workspace);
            await db.SaveChangesAsync();
            workspaceId = workspace.Id;

            db.WorkspaceMembers.Add(new WorkspaceMember { WorkspaceId = workspaceId, UserId = userId, Role = WorkspaceRole.Owner, JoinedAt = DateTime.UtcNow });
            db.UserLogins.Add(new UserLogin { UserId = userId, Provider = "Google", ProviderKey = "key", LinkedAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
        }

        await using (var db = fixture.CreateContext(workspaceId: workspaceId))
        {
            var book = new Book { Title = "Ada's Book" };
            db.Books.Add(book);
            await db.SaveChangesAsync();
            bookId = book.Id;

            var chapter = new Chapter { BookId = bookId, Title = "Chapter" };
            db.Chapters.Add(chapter);
            await db.SaveChangesAsync();

            db.Scenes.Add(new Scene { ChapterId = chapter.Id, Title = "Scene" });
            db.Notes.Add(new Note { EntityType = NoteEntityType.Book, EntityId = bookId, Content = "A note" });
            await db.SaveChangesAsync();
        }

        await using (var db = fixture.CreateContext(workspaceId: workspaceId))
        {
            var sut = new AccountDeletionService(db);
            await sut.DeleteAsync(userId);
        }

        await using var reader = fixture.CreateContext(workspaceId: workspaceId);
        Assert.False(await reader.Users.AnyAsync(u => u.Id == userId));
        Assert.False(await reader.UserLogins.AnyAsync(l => l.UserId == userId));
        Assert.False(await reader.WorkspaceMembers.AnyAsync(m => m.WorkspaceId == workspaceId));
        Assert.False(await reader.Workspaces.AnyAsync(w => w.Id == workspaceId));
        Assert.False(await reader.Books.IgnoreQueryFilters().AnyAsync(b => b.Id == bookId));
        Assert.False(await reader.Chapters.IgnoreQueryFilters().AnyAsync(c => c.BookId == bookId));
        Assert.False(await reader.Scenes.IgnoreQueryFilters().AnyAsync(s => s.WorkspaceId == workspaceId));
        Assert.False(await reader.Notes.IgnoreQueryFilters().AnyAsync(n => n.WorkspaceId == workspaceId));
    }

    [Fact]
    public async Task DeleteAsync_OnASharedWorkspace_OnlyRemovesTheDeletedUsersMembership()
    {
        using var fixture = new SqliteContextFixture();
        int ownerId, otherId, workspaceId, bookId;

        await using (var db = fixture.CreateContext(workspaceId: 1))
        {
            var owner = new User { DisplayName = "Owner", Email = "owner@example.com" };
            var other = new User { DisplayName = "Other", Email = "other@example.com" };
            db.Users.AddRange(owner, other);
            await db.SaveChangesAsync();
            ownerId = owner.Id;
            otherId = other.Id;

            var workspace = new Workspace { Name = "Shared Workspace", CreatedByUserId = ownerId };
            db.Workspaces.Add(workspace);
            await db.SaveChangesAsync();
            workspaceId = workspace.Id;

            db.WorkspaceMembers.Add(new WorkspaceMember { WorkspaceId = workspaceId, UserId = ownerId, Role = WorkspaceRole.Owner, JoinedAt = DateTime.UtcNow });
            db.WorkspaceMembers.Add(new WorkspaceMember { WorkspaceId = workspaceId, UserId = otherId, Role = WorkspaceRole.Editor, JoinedAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
        }

        await using (var db = fixture.CreateContext(workspaceId: workspaceId))
        {
            var book = new Book { Title = "Shared Book" };
            db.Books.Add(book);
            await db.SaveChangesAsync();
            bookId = book.Id;
        }

        await using (var db = fixture.CreateContext(workspaceId: workspaceId))
        {
            var sut = new AccountDeletionService(db);
            await sut.DeleteAsync(otherId);
        }

        await using var reader = fixture.CreateContext(workspaceId: workspaceId);
        Assert.False(await reader.Users.AnyAsync(u => u.Id == otherId));
        Assert.True(await reader.Users.AnyAsync(u => u.Id == ownerId));
        Assert.True(await reader.Workspaces.AnyAsync(w => w.Id == workspaceId));
        Assert.True(await reader.Books.AnyAsync(b => b.Id == bookId));
        Assert.False(await reader.WorkspaceMembers.AnyAsync(m => m.UserId == otherId));
        Assert.True(await reader.WorkspaceMembers.AnyAsync(m => m.UserId == ownerId));
    }
}
