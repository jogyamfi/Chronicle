using Chronicle.Tests.Support;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Moq;

namespace Chronicle.Tests.Services;

public class SearchServiceTests
{
    private static Mock<ISceneSearchProvider> MockSceneSearch(IReadOnlyList<SceneSearchResult>? results = null)
    {
        var mock = new Mock<ISceneSearchProvider>();
        mock.Setup(p => p.SearchScenesAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>()))
            .ReturnsAsync(results ?? Array.Empty<SceneSearchResult>());
        return mock;
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SearchAsync_ReturnsEmpty_WhenQueryHasNoTokens(string? query)
    {
        using var fixture = new SqliteContextFixture();
        await using var db = fixture.CreateContext();
        var sceneSearch = MockSceneSearch();
        var sut = new SearchService(db, sceneSearch.Object);

        var result = await sut.SearchAsync(bookId: 1, query);

        Assert.Equal(0, result.TotalCount);
        sceneSearch.Verify(
            p => p.SearchScenesAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>()),
            Times.Never);
    }

    [Fact]
    public async Task SearchAsync_DelegatesSceneSearch_ToProvider_WithBookIdAndTokens()
    {
        using var fixture = new SqliteContextFixture();
        await using var db = fixture.CreateContext();
        var sceneHit = new SceneSearchResult(1, "Scene", 2, "Chapter", "snippet");
        var sceneSearch = MockSceneSearch(new[] { sceneHit });
        var sut = new SearchService(db, sceneSearch.Object);

        var result = await sut.SearchAsync(bookId: 42, "dragon fire");

        Assert.Single(result.Scenes);
        Assert.Same(sceneHit, result.Scenes[0]);
        sceneSearch.Verify(p => p.SearchScenesAsync(
            42, "dragon fire", It.Is<IReadOnlyList<string>>(t => t.SequenceEqual(new[] { "dragon", "fire" }))));
    }

    [Fact]
    public async Task SearchAsync_FindsCharacterByNameOrAlias_ScopedToBookAndCaseInsensitive()
    {
        using var fixture = new SqliteContextFixture();
        int bookOneId, bookTwoId;
        await using (var db = fixture.CreateContext())
        {
            var bookOne = new Book { Title = "Book One" };
            var bookTwo = new Book { Title = "Book Two" };
            db.Books.AddRange(bookOne, bookTwo);
            await db.SaveChangesAsync();
            bookOneId = bookOne.Id;
            bookTwoId = bookTwo.Id;

            db.Characters.AddRange(
                new Character { BookId = bookOneId, Name = "Frodo Baggins", Aliases = "Mr. Underhill" },
                new Character { BookId = bookOneId, Name = "Samwise Gamgee" },
                new Character { BookId = bookTwoId, Name = "Underhill Match" });
            await db.SaveChangesAsync();
        }

        await using var readDb = fixture.CreateContext();
        var sut = new SearchService(readDb, MockSceneSearch().Object);

        var byName = await sut.SearchAsync(bookOneId, "frodo");
        var byAlias = await sut.SearchAsync(bookOneId, "underhill");

        Assert.Single(byName.Characters);
        Assert.Equal("Frodo Baggins", byName.Characters[0].Name);

        Assert.Single(byAlias.Characters);
        Assert.Equal("Frodo Baggins", byAlias.Characters[0].Name);
    }

    [Fact]
    public async Task SearchAsync_FindsNotes_AndResolvesEntityLabels_ScopedToBook()
    {
        using var fixture = new SqliteContextFixture();
        int bookId;
        await using (var db = fixture.CreateContext())
        {
            var book = new Book { Title = "Book" };
            var otherBook = new Book { Title = "Other Book" };
            db.Books.AddRange(book, otherBook);
            await db.SaveChangesAsync();
            bookId = book.Id;

            var chapter = new Chapter { BookId = bookId, Title = "The Beginning", SortOrder = 0 };
            var otherChapter = new Chapter { BookId = otherBook.Id, Title = "Elsewhere", SortOrder = 0 };
            db.Chapters.AddRange(chapter, otherChapter);
            await db.SaveChangesAsync();

            db.Notes.AddRange(
                new Note { EntityType = NoteEntityType.Chapter, EntityId = chapter.Id, Content = "remember the treasure map" },
                new Note { EntityType = NoteEntityType.Chapter, EntityId = otherChapter.Id, Content = "also a treasure map" });
            await db.SaveChangesAsync();
        }

        await using var readDb = fixture.CreateContext();
        var sut = new SearchService(readDb, MockSceneSearch().Object);

        var result = await sut.SearchAsync(bookId, "treasure");

        var note = Assert.Single(result.Notes);
        Assert.Equal("Chapter · The Beginning", note.EntityLabel);
    }
}
