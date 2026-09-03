using Chronicle.Tests.Support;
using Chronicle.Web.Models;
using Chronicle.Web.Services;

namespace Chronicle.Tests.Services;

public class BinderServiceTests
{
    [Fact]
    public async Task BuildTreeAsync_ReturnsNull_WhenBookMissing()
    {
        using var fixture = new SqliteContextFixture();
        await using var db = fixture.CreateContext();
        var sut = new BinderService(db);

        var result = await sut.BuildTreeAsync(bookId: 999);

        Assert.Null(result);
    }

    [Fact]
    public async Task BuildTreeAsync_BuildsPartsChaptersAndScenes_InSortOrderWithWordCounts()
    {
        using var fixture = new SqliteContextFixture();
        int bookId;
        await using (var db = fixture.CreateContext())
        {
            var book = new Book { Title = "My Book" };
            db.Books.Add(book);
            await db.SaveChangesAsync();
            bookId = book.Id;

            var seededPart = new Part { BookId = bookId, Title = "Part One", SortOrder = 0 };
            db.Parts.Add(seededPart);
            await db.SaveChangesAsync();

            var chapterInPart = new Chapter { BookId = bookId, PartId = seededPart.Id, Title = "Chapter A", SortOrder = 0 };
            var looseChapter = new Chapter { BookId = bookId, PartId = null, Title = "Chapter B", SortOrder = 1 };
            db.Chapters.AddRange(chapterInPart, looseChapter);
            await db.SaveChangesAsync();

            db.Scenes.AddRange(
                new Scene { ChapterId = chapterInPart.Id, Title = "Scene 2", SortOrder = 1, Content = "one two" },
                new Scene { ChapterId = chapterInPart.Id, Title = "Scene 1", SortOrder = 0, Content = "one two three" });
            await db.SaveChangesAsync();
        }

        await using var readDb = fixture.CreateContext();
        var sut = new BinderService(readDb);

        var tree = await sut.BuildTreeAsync(bookId);

        Assert.NotNull(tree);
        Assert.Equal("My Book", tree!.BookTitle);
        var part = Assert.Single(tree.Parts);
        Assert.Equal("Part One", part.Title);
        var chapter = Assert.Single(part.Chapters);
        Assert.Equal("Chapter A", chapter.Title);
        Assert.Equal(2, chapter.Scenes.Count);
        // Scenes ordered by SortOrder, not insertion order.
        Assert.Equal("Scene 1", chapter.Scenes[0].Title);
        Assert.Equal(3, chapter.Scenes[0].WordCount);
        Assert.Equal("Scene 2", chapter.Scenes[1].Title);
        Assert.Equal(2, chapter.Scenes[1].WordCount);

        var loose = Assert.Single(tree.LooseChapters);
        Assert.Equal("Chapter B", loose.Title);
        Assert.Empty(loose.Scenes);
    }

    [Fact]
    public async Task BuildTreeForCurrentAsync_UsesCookieBookId_WhenValid()
    {
        using var fixture = new SqliteContextFixture();
        int targetBookId;
        await using (var db = fixture.CreateContext())
        {
            var other = new Book { Title = "Aardvark" };
            var target = new Book { Title = "Zebra" };
            db.Books.AddRange(other, target);
            await db.SaveChangesAsync();
            targetBookId = target.Id;
        }

        await using var readDb = fixture.CreateContext();
        var sut = new BinderService(readDb);

        var tree = await sut.BuildTreeForCurrentAsync(targetBookId);

        Assert.NotNull(tree);
        Assert.Equal("Zebra", tree!.BookTitle);
    }

    [Fact]
    public async Task BuildTreeForCurrentAsync_FallsBackToFirstBookByTitle_WhenCookieMissingOrInvalid()
    {
        using var fixture = new SqliteContextFixture();
        await using (var db = fixture.CreateContext())
        {
            db.Books.AddRange(new Book { Title = "Zebra" }, new Book { Title = "Aardvark" });
            await db.SaveChangesAsync();
        }

        await using var readDb = fixture.CreateContext();
        var sut = new BinderService(readDb);

        var withoutCookie = await sut.BuildTreeForCurrentAsync(cookieBookId: null);
        var withInvalidCookie = await sut.BuildTreeForCurrentAsync(cookieBookId: 12345);

        Assert.Equal("Aardvark", withoutCookie!.BookTitle);
        Assert.Equal("Aardvark", withInvalidCookie!.BookTitle);
    }
}
