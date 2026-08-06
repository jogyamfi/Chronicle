namespace Chronicle.Web.Models;

public class ChapterTag
{
    public int ChapterId { get; set; }
    public Chapter Chapter { get; set; } = null!;

    public int TagId { get; set; }
    public Tag Tag { get; set; } = null!;
}
