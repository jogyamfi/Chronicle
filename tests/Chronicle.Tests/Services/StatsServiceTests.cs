using Chronicle.Tests.Support;
using Chronicle.Web.Models;
using Chronicle.Web.Services;

namespace Chronicle.Tests.Services;

public class StatsServiceTests
{
    [Fact]
    public async Task GetBookStatsAsync_ReturnsEmpty_WhenBookMissing()
    {
        using var fixture = new SqliteContextFixture();
        await using var db = fixture.CreateContext();
        var sut = new StatsService(db);

        var stats = await sut.GetBookStatsAsync(bookId: 999);

        Assert.Equal(BookStats.Empty, stats);
    }

    [Fact]
    public async Task GetBookStatsAsync_SumsWordsPerChapterAndOverallTotal()
    {
        using var fixture = new SqliteContextFixture();
        int bookId;
        await using (var db = fixture.CreateContext())
        {
            var book = new Book { Title = "Book", WordCountTarget = 1000 };
            db.Books.Add(book);
            await db.SaveChangesAsync();
            bookId = book.Id;

            var chapterOne = new Chapter { BookId = bookId, Title = "Chapter One", SortOrder = 0, WordCountTarget = 50 };
            var chapterTwo = new Chapter { BookId = bookId, Title = "Chapter Two", SortOrder = 1 };
            db.Chapters.AddRange(chapterOne, chapterTwo);
            await db.SaveChangesAsync();

            db.Scenes.AddRange(
                new Scene { ChapterId = chapterOne.Id, Title = "S1", SortOrder = 0, Content = "one two three" },
                new Scene { ChapterId = chapterOne.Id, Title = "S2", SortOrder = 1, Content = "four five" });
            await db.SaveChangesAsync();
        }

        await using var readDb = fixture.CreateContext();
        var sut = new StatsService(readDb);

        var stats = await sut.GetBookStatsAsync(bookId);

        Assert.Equal(5, stats.TotalWords);
        Assert.Equal(1000, stats.WordCountTarget);
        Assert.Equal(2, stats.Chapters.Count);
        var chapterOneProgress = stats.Chapters.Single(c => c.Title == "Chapter One");
        Assert.Equal(5, chapterOneProgress.Words);
        Assert.Equal(50, chapterOneProgress.Target);
        var chapterTwoProgress = stats.Chapters.Single(c => c.Title == "Chapter Two");
        Assert.Equal(0, chapterTwoProgress.Words);
    }

    [Fact]
    public async Task GetBookStatsAsync_ComputesTodayWords_FromWritingSessionsOnly()
    {
        using var fixture = new SqliteContextFixture();
        int bookId;
        var today = DateOnly.FromDateTime(DateTime.Now);
        await using (var db = fixture.CreateContext())
        {
            var book = new Book { Title = "Book" };
            db.Books.Add(book);
            await db.SaveChangesAsync();
            bookId = book.Id;

            var chapter = new Chapter { BookId = bookId, Title = "Chapter", SortOrder = 0 };
            db.Chapters.Add(chapter);
            await db.SaveChangesAsync();

            var scene = new Scene { ChapterId = chapter.Id, Title = "Scene", SortOrder = 0 };
            db.Scenes.Add(scene);
            await db.SaveChangesAsync();

            db.WritingSessions.AddRange(
                new WritingSession { SceneId = scene.Id, Date = today, WordsWritten = 120, WordCountAtEnd = 120 },
                new WritingSession { SceneId = scene.Id, Date = today.AddDays(-3), WordsWritten = 999, WordCountAtEnd = 999 });
            await db.SaveChangesAsync();
        }

        await using var readDb = fixture.CreateContext();
        var sut = new StatsService(readDb);

        var stats = await sut.GetBookStatsAsync(bookId);

        Assert.Equal(120, stats.TodayWords);
    }

    [Fact]
    public async Task GetBookStatsAsync_StreakCountsConsecutiveDaysEndingToday_AndStopsAtGap()
    {
        using var fixture = new SqliteContextFixture();
        int bookId;
        var today = DateOnly.FromDateTime(DateTime.Now);
        await using (var db = fixture.CreateContext())
        {
            var book = new Book { Title = "Book" };
            db.Books.Add(book);
            await db.SaveChangesAsync();
            bookId = book.Id;

            var chapter = new Chapter { BookId = bookId, Title = "Chapter", SortOrder = 0 };
            db.Chapters.Add(chapter);
            await db.SaveChangesAsync();

            var scene = new Scene { ChapterId = chapter.Id, Title = "Scene", SortOrder = 0 };
            db.Scenes.Add(scene);
            await db.SaveChangesAsync();

            // Activity today, yesterday, day-before-yesterday, then a gap at -3 (no streak beyond that).
            db.WritingSessions.AddRange(
                new WritingSession { SceneId = scene.Id, Date = today, WordsWritten = 10, WordCountAtEnd = 10 },
                new WritingSession { SceneId = scene.Id, Date = today.AddDays(-1), WordsWritten = 10, WordCountAtEnd = 10 },
                new WritingSession { SceneId = scene.Id, Date = today.AddDays(-2), WordsWritten = 10, WordCountAtEnd = 10 },
                new WritingSession { SceneId = scene.Id, Date = today.AddDays(-4), WordsWritten = 10, WordCountAtEnd = 10 });
            await db.SaveChangesAsync();
        }

        await using var readDb = fixture.CreateContext();
        var sut = new StatsService(readDb);

        var stats = await sut.GetBookStatsAsync(bookId);

        Assert.Equal(3, stats.DailyStreak);
    }
}
