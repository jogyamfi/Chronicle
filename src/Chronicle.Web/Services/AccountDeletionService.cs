using Chronicle.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Services;

public interface IAccountDeletionService
{
    /// <summary>
    /// Deletes the User and everything in any Workspace they solely own. A Workspace they share
    /// with others (not reachable in v1, which has no sharing UI, but the data model already
    /// supports it) is left intact; only this user's membership in it is removed.
    /// </summary>
    Task DeleteAsync(int userId, CancellationToken cancellationToken = default);
}

public class AccountDeletionService : IAccountDeletionService
{
    private readonly AppDbContext _db;

    public AccountDeletionService(AppDbContext db)
    {
        _db = db;
    }

    public async Task DeleteAsync(int userId, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var workspaceIds = await _db.WorkspaceMembers
            .Where(m => m.UserId == userId)
            .Select(m => m.WorkspaceId)
            .ToListAsync(cancellationToken);

        foreach (var workspaceId in workspaceIds)
        {
            var memberCount = await _db.WorkspaceMembers.CountAsync(m => m.WorkspaceId == workspaceId, cancellationToken);
            if (memberCount > 1)
            {
                // Shared workspace: leave it and its content for the remaining members.
                await _db.WorkspaceMembers
                    .Where(m => m.WorkspaceId == workspaceId && m.UserId == userId)
                    .ExecuteDeleteAsync(cancellationToken);
                continue;
            }

            // Sole member: Book/Note have no DB-level FK to Workspace (Decision 2 deliberately
            // avoided that, to dodge a cascade-delete diamond), so they must be removed by hand;
            // everything under a Book (Parts, Chapters, Scenes, ...) cascades from it at the DB level.
            // IgnoreQueryFilters because workspaceId here is independently verified via
            // WorkspaceMembers, not the ambient (and possibly different) active-workspace accessor.
            await _db.Notes.IgnoreQueryFilters().Where(n => n.WorkspaceId == workspaceId).ExecuteDeleteAsync(cancellationToken);
            await _db.Books.IgnoreQueryFilters().Where(b => b.WorkspaceId == workspaceId).ExecuteDeleteAsync(cancellationToken);
            await _db.Workspaces.Where(w => w.Id == workspaceId).ExecuteDeleteAsync(cancellationToken);
        }

        // Invitation.CreatedByUserId/AcceptedByUserId are ON DELETE RESTRICT; any left over from a
        // workspace this account didn't solely own would otherwise block deleting the User row.
        await _db.Invitations
            .Where(i => i.CreatedByUserId == userId || i.AcceptedByUserId == userId)
            .ExecuteDeleteAsync(cancellationToken);

        // Cascades UserLogins and any remaining WorkspaceMembers.
        await _db.Users.Where(u => u.Id == userId).ExecuteDeleteAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }
}
