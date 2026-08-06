using Chronicle.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Services;

public interface IStatsService
{
    Task<BookStats> GetBookStatsAsync(int bookId, int recentDays = 30);
}

/// <summary>Aggregated progress analytics for a Book (totals, streak, per-chapter and per-day breakdowns).</summary>
public record BookStats(
    int TotalWords,
    int? WordCountTarget,
    int TodayWords,
    int DailyStreak,
    IReadOnlyList<ChapterProgress> Chapters,
    IReadOnlyList<DailyWords> RecentDays)
{
    public static BookStats Empty { get; } =
        new(0, null, 0, 0, Array.Empty<ChapterProgress>(), Array.Empty<DailyWords>());
}

public record ChapterProgress(int ChapterId, string Title, int Words, int? Target);

public record DailyWords(DateOnly Date, int Words);

public class StatsService : IStatsService
{
    private readonly AppDbContext _db;

    public StatsService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<BookStats> GetBookStatsAsync(int bookId, int recentDays = 30)
    {
        var book = await _db.Books
            .Where(b => b.Id == bookId)
            .Select(b => new { b.WordCountTarget })
            .FirstOrDefaultAsync();
        if (book is null)
        {
            return BookStats.Empty;
        }

        var chapters = await _db.Chapters
            .Where(c => c.BookId == bookId)
            .OrderBy(c => c.SortOrder)
            .Select(c => new { c.Id, c.Title, c.SortOrder, c.WordCountTarget })
            .ToListAsync();

        var scenes = await _db.Scenes
            .Where(s => s.Chapter.BookId == bookId)
            .Select(s => new { s.ChapterId, s.Content })
            .ToListAsync();

        var wordsByChapter = scenes
            .GroupBy(s => s.ChapterId)
            .ToDictionary(g => g.Key, g => g.Sum(s => WordCountHelper.Count(s.Content)));

        var chapterProgress = chapters
            .Select(c => new ChapterProgress(
                c.Id,
                c.Title,
                wordsByChapter.TryGetValue(c.Id, out var w) ? w : 0,
                c.WordCountTarget))
            .ToList();

        var totalWords = wordsByChapter.Values.Sum();

        var sessions = await _db.WritingSessions
            .Where(ws => ws.Scene.Chapter.BookId == bookId)
            .GroupBy(ws => ws.Date)
            .Select(g => new { Date = g.Key, Words = g.Sum(ws => ws.WordsWritten) })
            .ToListAsync();
        var wordsByDay = sessions.ToDictionary(s => s.Date, s => s.Words);

        var today = DateOnly.FromDateTime(DateTime.Now);
        var todayWords = wordsByDay.TryGetValue(today, out var tw) ? tw : 0;

        var span = Math.Max(1, recentDays);
        var recent = new List<DailyWords>(span);
        for (var i = span - 1; i >= 0; i--)
        {
            var date = today.AddDays(-i);
            recent.Add(new DailyWords(date, wordsByDay.TryGetValue(date, out var w) && w > 0 ? w : 0));
        }

        var streak = ComputeStreak(wordsByDay, today);

        return new BookStats(totalWords, book.WordCountTarget, todayWords, streak, chapterProgress, recent);
    }

    private static int ComputeStreak(IReadOnlyDictionary<DateOnly, int> wordsByDay, DateOnly today)
    {
        bool HasActivity(DateOnly d) => wordsByDay.TryGetValue(d, out var w) && w > 0;

        // Anchor at today if there is activity, otherwise allow the streak to end yesterday.
        var cursor = HasActivity(today) ? today : today.AddDays(-1);
        var streak = 0;
        while (HasActivity(cursor))
        {
            streak++;
            cursor = cursor.AddDays(-1);
        }

        return streak;
    }
}
