using Chronicle.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ---- Core hierarchy ----
        modelBuilder.Entity<Book>(e =>
        {
            e.Property(b => b.Title).IsRequired().HasMaxLength(300);
            e.HasIndex(b => b.Title);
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
            e.HasOne(s => s.Scene)
                .WithMany(sc => sc.Snapshots)
                .HasForeignKey(s => s.SceneId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<WritingSession>(e =>
        {
            e.HasIndex(w => new { w.SceneId, w.Date });
            e.HasIndex(w => w.Date);
            e.HasOne(w => w.Scene)
                .WithMany(sc => sc.WritingSessions)
                .HasForeignKey(w => w.SceneId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ---- Polymorphic notes ----
        modelBuilder.Entity<Note>(e =>
        {
            e.HasIndex(n => new { n.EntityType, n.EntityId });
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

        SeedData(modelBuilder);
    }

    private static void SeedData(ModelBuilder modelBuilder)
    {
        // Fixed timestamp so migrations remain deterministic.
        var seedDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        modelBuilder.Entity<Book>().HasData(new Book
        {
            Id = 1,
            Title = "My First Book",
            Subtitle = "A Chronicle sample project",
            Description = "This sample Book was created on first run. Edit or delete it to begin your own manuscript.",
            Genre = "Fantasy",
            WordCountTarget = 80000,
            CreatedAt = seedDate,
            UpdatedAt = seedDate
        });

        modelBuilder.Entity<Part>().HasData(new Part
        {
            Id = 1,
            BookId = 1,
            Title = "Part One",
            Synopsis = "The opening movement of the story.",
            SortOrder = 0,
            Status = WorkStatus.Draft,
            CreatedAt = seedDate,
            UpdatedAt = seedDate
        });

        modelBuilder.Entity<Chapter>().HasData(new Chapter
        {
            Id = 1,
            BookId = 1,
            PartId = 1,
            Title = "Chapter One",
            Synopsis = "Where it all begins.",
            SortOrder = 0,
            Status = WorkStatus.Draft,
            CreatedAt = seedDate,
            UpdatedAt = seedDate
        });

        modelBuilder.Entity<Scene>().HasData(new Scene
        {
            Id = 1,
            ChapterId = 1,
            Title = "Opening Scene",
            Synopsis = "The very first index card.",
            Content = "# Opening Scene\n\nStart writing here...",
            SortOrder = 0,
            Status = SceneStatus.Draft,
            CreatedAt = seedDate,
            UpdatedAt = seedDate
        });
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        StampTimestamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        StampTimestamps();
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
    }
}
