using Chronicle.Tests.Support;
using Chronicle.Web.Configuration;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Chronicle.Tests.Services;

public class UserProvisioningServiceTests
{
    private static IOptions<AuthenticationOptions> BuildOptions(RegistrationMode mode = RegistrationMode.Open) =>
        Options.Create(new AuthenticationOptions { RegistrationMode = mode });

    [Fact]
    public async Task ResolveOrProvisionAsync_NewUser_CreatesWorkspaceOwnerMembershipAndStarterBook()
    {
        using var fixture = new SqliteContextFixture();
        // No active workspace yet: mirrors the real request, where provisioning runs before sign-in.
        await using var db = fixture.CreateContext(workspaceId: null, role: null);
        var sut = new UserProvisioningService(db, BuildOptions());

        var info = new ExternalLoginInfo("Google", "provider-key-1", "ada@example.com", true, "Ada Lovelace", null);
        var result = await sut.ResolveOrProvisionAsync(info);

        var signedIn = Assert.IsType<ProvisioningResult.SignedIn>(result);
        var user = signedIn.User;

        await using var reader = fixture.CreateContext(workspaceId: null, role: null);
        var membership = await reader.WorkspaceMembers.SingleAsync(m => m.UserId == user.Id);
        Assert.Equal(WorkspaceRole.Owner, membership.Role);

        await using var workspaceReader = fixture.CreateContext(workspaceId: membership.WorkspaceId);
        var book = await workspaceReader.Books.SingleAsync();
        Assert.Equal(membership.WorkspaceId, book.WorkspaceId);

        var chapter = await workspaceReader.Chapters.SingleAsync();
        var scene = await workspaceReader.Scenes.SingleAsync();
        Assert.Equal(membership.WorkspaceId, chapter.WorkspaceId);
        Assert.Equal(membership.WorkspaceId, scene.WorkspaceId);
        Assert.Equal(chapter.Id, scene.ChapterId);
    }

    [Fact]
    public async Task ResolveOrProvisionAsync_PendingApprovalUser_StillGetsStarterContent()
    {
        using var fixture = new SqliteContextFixture();
        await using var db = fixture.CreateContext(workspaceId: null, role: null);
        var sut = new UserProvisioningService(db, BuildOptions(RegistrationMode.ApprovalRequired));

        var info = new ExternalLoginInfo("Google", "provider-key-2", "grace@example.com", true, "Grace Hopper", null);
        var result = await sut.ResolveOrProvisionAsync(info);

        Assert.IsType<ProvisioningResult.PendingApproval>(result);

        await using var reader = fixture.CreateContext(workspaceId: null, role: null);
        var user = await reader.Users.SingleAsync(u => u.Email == "grace@example.com");
        Assert.Equal(UserStatus.PendingApproval, user.Status);

        var membership = await reader.WorkspaceMembers.SingleAsync(m => m.UserId == user.Id);
        await using var workspaceReader = fixture.CreateContext(workspaceId: membership.WorkspaceId);
        Assert.NotNull(await workspaceReader.Books.SingleOrDefaultAsync());
    }

    [Fact]
    public async Task ResolveOrProvisionLocalAdminAsync_CreatesAnActiveAdminWithWorkspaceAndStarterContent()
    {
        using var fixture = new SqliteContextFixture();
        await using var db = fixture.CreateContext(workspaceId: null, role: null);
        var sut = new UserProvisioningService(db, BuildOptions());

        var admin = await sut.ResolveOrProvisionLocalAdminAsync("Admin@Localhost", "Local Admin");

        Assert.True(admin.IsAdmin);
        Assert.Equal(UserStatus.Active, admin.Status);
        Assert.Equal("admin@localhost", admin.Email);

        await using var reader = fixture.CreateContext(workspaceId: null, role: null);
        var login = await reader.UserLogins.SingleAsync(l => l.UserId == admin.Id);
        Assert.Equal(UserProvisioningService.LocalProvider, login.Provider);

        var membership = await reader.WorkspaceMembers.SingleAsync(m => m.UserId == admin.Id);
        Assert.Equal(WorkspaceRole.Owner, membership.Role);

        await using var workspaceReader = fixture.CreateContext(workspaceId: membership.WorkspaceId);
        Assert.NotNull(await workspaceReader.Books.SingleOrDefaultAsync());
    }

    [Fact]
    public async Task ResolveOrProvisionLocalAdminAsync_IsIdempotent()
    {
        using var fixture = new SqliteContextFixture();
        int firstId;

        await using (var db = fixture.CreateContext(workspaceId: null, role: null))
        {
            var sut = new UserProvisioningService(db, BuildOptions());
            firstId = (await sut.ResolveOrProvisionLocalAdminAsync("admin@localhost", "Local Admin")).Id;
        }

        await using (var db = fixture.CreateContext(workspaceId: null, role: null))
        {
            var sut = new UserProvisioningService(db, BuildOptions());
            var again = await sut.ResolveOrProvisionLocalAdminAsync("admin@localhost", "Local Admin");
            Assert.Equal(firstId, again.Id);
        }

        await using var reader = fixture.CreateContext(workspaceId: null, role: null);
        Assert.Equal(1, await reader.Users.CountAsync());
        Assert.Equal(1, await reader.WorkspaceMembers.CountAsync());
    }

    [Fact]
    public async Task ResolveOrProvisionLocalAdminAsync_RestoresAdminRightsOnADisabledAccount()
    {
        using var fixture = new SqliteContextFixture();

        await using (var db = fixture.CreateContext(workspaceId: null, role: null))
        {
            var sut = new UserProvisioningService(db, BuildOptions());
            var admin = await sut.ResolveOrProvisionLocalAdminAsync("admin@localhost", "Local Admin");
            admin.IsAdmin = false;
            admin.Status = UserStatus.Disabled;
            await db.SaveChangesAsync();
        }

        await using (var db = fixture.CreateContext(workspaceId: null, role: null))
        {
            var sut = new UserProvisioningService(db, BuildOptions());
            var admin = await sut.ResolveOrProvisionLocalAdminAsync("admin@localhost", "Local Admin");
            Assert.True(admin.IsAdmin);
            Assert.Equal(UserStatus.Active, admin.Status);
        }
    }

    [Fact]
    public async Task ResolveOrProvisionLocalAdminAsync_AdoptsAnExistingSocialAccountWithTheSameEmail()
    {
        using var fixture = new SqliteContextFixture();
        int socialUserId;

        await using (var db = fixture.CreateContext(workspaceId: null, role: null))
        {
            var sut = new UserProvisioningService(db, BuildOptions());
            var info = new ExternalLoginInfo("Google", "key", "admin@localhost", true, "Social User", null);
            var result = Assert.IsType<ProvisioningResult.SignedIn>(await sut.ResolveOrProvisionAsync(info));
            socialUserId = result.User.Id;
        }

        await using (var db = fixture.CreateContext(workspaceId: null, role: null))
        {
            var sut = new UserProvisioningService(db, BuildOptions());
            var admin = await sut.ResolveOrProvisionLocalAdminAsync("admin@localhost", "Local Admin");
            Assert.Equal(socialUserId, admin.Id);
            Assert.True(admin.IsAdmin);
        }

        await using var reader = fixture.CreateContext(workspaceId: null, role: null);
        Assert.Equal(1, await reader.Users.CountAsync());
        // Both identities now point at the one account, and it kept its single workspace.
        Assert.Equal(2, await reader.UserLogins.CountAsync(l => l.UserId == socialUserId));
        Assert.Equal(1, await reader.WorkspaceMembers.CountAsync(m => m.UserId == socialUserId));
    }
}
