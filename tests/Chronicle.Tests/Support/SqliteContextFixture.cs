using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Tests.Support;

/// <summary>
/// Creates an <see cref="AppDbContext"/> backed by a real SQLite in-memory database (as opposed to
/// the EF InMemory provider) so relational behaviour like EF.Functions.Like and cascade deletes
/// matches what the app actually runs against.
/// </summary>
public sealed class SqliteContextFixture : IDisposable
{
    private readonly SqliteConnection _connection;

    public SqliteContextFixture()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public AppDbContext CreateContext(int? workspaceId = 1, WorkspaceRole? role = WorkspaceRole.Owner)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;
        return new AppDbContext(options, new FixedWorkspaceAccessor(workspaceId, role));
    }

    public void Dispose() => _connection.Dispose();

    /// <summary>Tests default to a single Owner in Workspace 1; scoping tests vary it to prove isolation.</summary>
    private sealed class FixedWorkspaceAccessor : ICurrentWorkspaceAccessor
    {
        public FixedWorkspaceAccessor(int? workspaceId, WorkspaceRole? role)
        {
            WorkspaceId = workspaceId;
            Role = role;
        }

        public int? WorkspaceId { get; }
        public WorkspaceRole? Role { get; }
    }
}
