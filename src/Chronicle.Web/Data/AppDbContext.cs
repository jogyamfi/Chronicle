using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Data;

public class AppDbContext : DbContext, IDataProtectionKeyContext
{
    private readonly ICurrentWorkspaceAccessor? _workspaceAccessor;

    public AppDbContext(DbContextOptions<AppDbContext> options, ICurrentWorkspaceAccessor? workspaceAccessor = null)
        : base(options)
    {
        _workspaceAccessor = workspaceAccessor;
    }

    // -1 matches no real Workspace, so the filter fails closed when there is no active workspace
    // (no accessor, no signed-in user, or no verified membership) — including at design time.
    private int CurrentWorkspaceId => _workspaceAccessor?.WorkspaceId ?? -1;

    public DbSet<Book> Books => Set<Book>();
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<Chapter> Chapters => Set<Chapter>();
    public DbSet<Scene> Scenes => Set<Scene>();
    public DbSet<PlotThread> PlotThreads => Set<PlotThread>();
    public DbSet<Character> Characters => Set<Character>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<TimelineEvent> TimelineEvents => Set<TimelineEvent>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<Snapshot> Snapshots => Set<Snapshot>();
    public DbSet<WritingSession> WritingSessions => Set<WritingSession>();
    public DbSet<PlotThreadScene> PlotThreadScenes => Set<PlotThreadScene>();
    public DbSet<SceneCharacter> SceneCharacters => Set<SceneCharacter>();
    public DbSet<SceneLocation> SceneLocations => Set<SceneLocation>();
    public DbSet<SceneTag> SceneTags => Set<SceneTag>();
    public DbSet<ChapterTag> ChapterTags => Set<ChapterTag>();
    public DbSet<CharacterTag> CharacterTags => Set<CharacterTag>();
    public DbSet<LocationTag> LocationTags => Set<LocationTag>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserLogin> UserLogins => Set<UserLogin>();
    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<WorkspaceMember> WorkspaceMembers => Set<WorkspaceMember>();
    public DbSet<Invitation> Invitations => Set<Invitation>();

    // IDataProtectionKeyContext requires a settable property (not the Set<T>() getter pattern used
    // above); keys are global, not workspace-scoped, so this is excluded from the query filter loop
    // the same way User/Workspace/etc. are (it simply doesn't implement IWorkspaceScoped).
    public DbSet<Microsoft.AspNetCore.DataProtection.EntityFrameworkCore.DataProtectionKey> DataProtectionKeys { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ---- Core hierarchy ----
        modelBuilder.Entity<Book>(e =>
        {
            e.Property(b => b.Title).IsRequired().HasMaxLength(300);
            e.HasIndex(b => b.Title);
            e.HasIndex(b => b.WorkspaceId);
        });

        modelBuilder.Entity<Part>(e =>
        {
            e.Property(p => p.Title).IsRequired().HasMaxLength(300);
            e.HasIndex(p => new { p.BookId, p.SortOrder });
            e.HasOne(p => p.Book)
                .WithMany(b => b.Parts)
                .HasForeignKey(p => p.BookId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Chapter>(e =>
        {
            e.Property(c => c.Title).IsRequired().HasMaxLength(300);
            e.HasIndex(c => new { c.BookId, c.SortOrder });
            e.HasIndex(c => c.PartId);
            e.HasIndex(c => c.WorkspaceId);
            e.HasOne(c => c.Book)
                .WithMany(b => b.Chapters)
                .HasForeignKey(c => c.BookId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(c => c.Part)
                .WithMany(p => p.Chapters)
                .HasForeignKey(c => c.PartId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Scene>(e =>
        {
            e.Property(s => s.Title).IsRequired().HasMaxLength(300);
            e.HasIndex(s => new { s.ChapterId, s.SortOrder });
            e.HasIndex(s => s.WorkspaceId);
            e.HasOne(s => s.Chapter)
                .WithMany(c => c.Scenes)
                .HasForeignKey(s => s.ChapterId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ---- Metadata owned by Book ----
        modelBuilder.Entity<PlotThread>(e =>
        {
            e.Property(p => p.Name).IsRequired().HasMaxLength(200);
            e.HasOne(p => p.Book)
                .WithMany(b => b.PlotThreads)
                .HasForeignKey(p => p.BookId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Character>(e =>
        {
            e.Property(c => c.Name).IsRequired().HasMaxLength(200);
            e.HasIndex(c => new { c.BookId, c.Name });
            e.HasOne(c => c.Book)
                .WithMany(b => b.Characters)
                .HasForeignKey(c => c.BookId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Location>(e =>
        {
            e.Property(l => l.Name).IsRequired().HasMaxLength(200);
            e.HasIndex(l => new { l.BookId, l.Name });
            e.HasOne(l => l.Book)
                .WithMany(b => b.Locations)
                .HasForeignKey(l => l.BookId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Tag>(e =>
        {
            e.Property(t => t.Name).IsRequired().HasMaxLength(100);
            e.HasIndex(t => new { t.BookId, t.Name }).IsUnique();
            e.HasOne(t => t.Book)
                .WithMany(b => b.Tags)
                .HasForeignKey(t => t.BookId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TimelineEvent>(e =>
        {
            e.Property(t => t.Title).IsRequired().HasMaxLength(300);
            e.HasIndex(t => new { t.BookId, t.SortOrder });
            e.HasOne(t => t.Book)
                .WithMany(b => b.TimelineEvents)
                .HasForeignKey(t => t.BookId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(t => t.LinkedScene)
                .WithMany()
                .HasForeignKey(t => t.LinkedSceneId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasOne(t => t.LinkedCharacter)
                .WithMany()
                .HasForeignKey(t => t.LinkedCharacterId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasOne(t => t.LinkedLocation)
                .WithMany()
                .HasForeignKey(t => t.LinkedLocationId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // ---- Scene children ----
        modelBuilder.Entity<Snapshot>(e =>
        {
            e.HasIndex(s => s.SceneId);
            e.HasIndex(s => s.WorkspaceId);
            e.HasOne(s => s.Scene)
                .WithMany(sc => sc.Snapshots)
                .HasForeignKey(s => s.SceneId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<WritingSession>(e =>
        {
            e.HasIndex(w => new { w.SceneId, w.Date });
            e.HasIndex(w => w.Date);
            e.HasIndex(w => w.WorkspaceId);
            e.HasOne(w => w.Scene)
                .WithMany(sc => sc.WritingSessions)
                .HasForeignKey(w => w.SceneId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ---- Polymorphic notes ----
        modelBuilder.Entity<Note>(e =>
        {
            e.HasIndex(n => new { n.EntityType, n.EntityId });
            e.HasIndex(n => n.WorkspaceId);
        });

        // ---- Many-to-many join tables ----
        modelBuilder.Entity<PlotThreadScene>(e =>
        {
            e.HasKey(x => new { x.PlotThreadId, x.SceneId });
            e.HasOne(x => x.PlotThread)
                .WithMany(p => p.PlotThreadScenes)
                .HasForeignKey(x => x.PlotThreadId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Scene)
                .WithMany(s => s.PlotThreadScenes)
                .HasForeignKey(x => x.SceneId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SceneCharacter>(e =>
        {
            e.HasKey(x => new { x.SceneId, x.CharacterId });
            e.HasOne(x => x.Scene)
                .WithMany(s => s.SceneCharacters)
                .HasForeignKey(x => x.SceneId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Character)
                .WithMany(c => c.SceneCharacters)
                .HasForeignKey(x => x.CharacterId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SceneLocation>(e =>
        {
            e.HasKey(x => new { x.SceneId, x.LocationId });
            e.HasOne(x => x.Scene)
                .WithMany(s => s.SceneLocations)
                .HasForeignKey(x => x.SceneId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Location)
                .WithMany(l => l.SceneLocations)
                .HasForeignKey(x => x.LocationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SceneTag>(e =>
        {
            e.HasKey(x => new { x.SceneId, x.TagId });
            e.HasOne(x => x.Scene)
                .WithMany(s => s.SceneTags)
                .HasForeignKey(x => x.SceneId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Tag)
                .WithMany(t => t.SceneTags)
                .HasForeignKey(x => x.TagId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ChapterTag>(e =>
        {
            e.HasKey(x => new { x.ChapterId, x.TagId });
            e.HasOne(x => x.Chapter)
                .WithMany(c => c.ChapterTags)
                .HasForeignKey(x => x.ChapterId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Tag)
                .WithMany(t => t.ChapterTags)
                .HasForeignKey(x => x.TagId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CharacterTag>(e =>
        {
            e.HasKey(x => new { x.CharacterId, x.TagId });
            e.HasOne(x => x.Character)
                .WithMany(c => c.CharacterTags)
                .HasForeignKey(x => x.CharacterId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Tag)
                .WithMany(t => t.CharacterTags)
                .HasForeignKey(x => x.TagId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<LocationTag>(e =>
        {
            e.HasKey(x => new { x.LocationId, x.TagId });
            e.HasOne(x => x.Location)
                .WithMany(l => l.LocationTags)
                .HasForeignKey(x => x.LocationId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Tag)
                .WithMany(t => t.LocationTags)
                .HasForeignKey(x => x.TagId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ---- Identity and workspace ----
        // Filter syntax for a partial/filtered index differs per provider dialect.
        var isSqlServer = Database.ProviderName?.Contains("SqlServer", StringComparison.OrdinalIgnoreCase) == true;
        var emailNotNullFilter = isSqlServer ? "[Email] IS NOT NULL" : "\"Email\" IS NOT NULL";

        modelBuilder.Entity<User>(e =>
        {
            e.Property(u => u.Email).HasMaxLength(320);
            e.Property(u => u.DisplayName).IsRequired().HasMaxLength(200);
            e.Property(u => u.AvatarUrl).HasMaxLength(500);
            e.HasIndex(u => u.Email).IsUnique().HasFilter(emailNotNullFilter);
        });

        modelBuilder.Entity<UserLogin>(e =>
        {
            e.Property(l => l.Provider).IsRequired().HasMaxLength(40);
            e.Property(l => l.ProviderKey).IsRequired().HasMaxLength(200);
            e.Property(l => l.ProviderEmail).HasMaxLength(320);
            e.HasIndex(l => new { l.Provider, l.ProviderKey }).IsUnique();
            e.HasOne(l => l.User)
                .WithMany(u => u.UserLogins)
                .HasForeignKey(l => l.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Workspace>(e =>
        {
            e.Property(w => w.Name).IsRequired().HasMaxLength(200);
            // Restrict (not Cascade) so a User with created Workspaces can't be deleted via a single
            // cascade path that also converges on WorkspaceMember through WorkspaceId — see plan risk notes.
            e.HasOne(w => w.CreatedByUser)
                .WithMany()
                .HasForeignKey(w => w.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WorkspaceMember>(e =>
        {
            e.HasIndex(m => new { m.WorkspaceId, m.UserId }).IsUnique();
            e.HasOne(m => m.Workspace)
                .WithMany(w => w.Members)
                .HasForeignKey(m => m.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(m => m.User)
                .WithMany(u => u.WorkspaceMembers)
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Invitation>(e =>
        {
            e.Property(i => i.Email).IsRequired().HasMaxLength(320);
            e.Property(i => i.Token).IsRequired().HasMaxLength(100);
            e.HasIndex(i => i.Token).IsUnique();
            e.HasOne(i => i.Workspace)
                .WithMany()
                .HasForeignKey(i => i.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(i => i.CreatedByUser)
                .WithMany()
                .HasForeignKey(i => i.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(i => i.AcceptedByUser)
                .WithMany()
                .HasForeignKey(i => i.AcceptedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        ApplyWorkspaceQueryFilters(modelBuilder);
    }

    // Applies `e => e.WorkspaceId == CurrentWorkspaceId` to every IWorkspaceScoped entity;
    // CurrentWorkspaceId is re-evaluated per query, so the filter stays live for the whole request.
    private void ApplyWorkspaceQueryFilters(ModelBuilder modelBuilder)
    {
        var setFilterMethod = typeof(AppDbContext).GetMethod(
            nameof(SetWorkspaceFilter), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var clrType = entityType.ClrType;
            if (!typeof(IWorkspaceScoped).IsAssignableFrom(clrType))
            {
                continue;
            }

            setFilterMethod.MakeGenericMethod(clrType).Invoke(this, new object[] { modelBuilder });
        }
    }

    private void SetWorkspaceFilter<TEntity>(ModelBuilder modelBuilder) where TEntity : class, IWorkspaceScoped
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(e => e.WorkspaceId == CurrentWorkspaceId);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        StampTimestamps();
        EnforceViewerCannotWrite();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        StampTimestamps();
        EnforceViewerCannotWrite();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void StampTimestamps()
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
                entry.Property(nameof(BaseEntity.CreatedAt)).IsModified = false;
            }
        }

        var workspaceId = _workspaceAccessor?.WorkspaceId;
        foreach (var entry in ChangeTracker.Entries<IWorkspaceScoped>())
        {
            if (entry.State == EntityState.Added)
            {
                if (workspaceId is int id)
                {
                    // Always wins over anything the caller set: the active workspace is the source of truth.
                    entry.Entity.WorkspaceId = id;
                }
                else if (entry.Entity.WorkspaceId == 0)
                {
                    // Fail loudly: stamping 0 would silently create a row no workspace can ever see.
                    throw new InvalidOperationException(
                        $"Cannot insert {entry.Entity.GetType().Name} because there is no active workspace for this request.");
                }
                // Else: no active workspace context (e.g. provisioning a new user before sign-in), but
                // an explicit WorkspaceId was already set by trusted server-side code — keep it.
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(nameof(IWorkspaceScoped.WorkspaceId)).IsModified = false;
            }
        }
    }

    // Viewer is read-only: write permission isn't expressible as a query filter, so it's enforced here.
    private void EnforceViewerCannotWrite()
    {
        if (_workspaceAccessor?.Role != WorkspaceRole.Viewer)
        {
            return;
        }

        var hasScopedWrite = ChangeTracker.Entries<IWorkspaceScoped>().Any(entry =>
            entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted);

        if (hasScopedWrite)
        {
            throw new InvalidOperationException("Viewers cannot modify workspace content.");
        }
    }
}
