namespace Chronicle.Web.Services;

/// <summary>Which slice of the manuscript to export.</summary>
public enum ExportScope
{
    Book = 0,
    Part = 1,
    Chapter = 2
}

/// <summary>Output file format.</summary>
public enum ExportFormat
{
    Markdown = 0,
    Docx = 1,
    Pdf = 2,
    Epub = 3
}

/// <summary>How structural (chapter/scene) titles are emitted.</summary>
public enum HeadingStyle
{
    /// <summary>Chapter heading followed by scene sub-headings.</summary>
    ChapterAndScene = 0,
    /// <summary>Only chapter headings; scenes separated by a divider.</summary>
    ChapterOnly = 1
}

/// <summary>Everything needed to run an export.</summary>
public class ExportRequest
{
    public int BookId { get; set; }
    public ExportScope Scope { get; set; }
    /// <summary>Part id (Scope=Part) or Chapter id (Scope=Chapter); ignored for Book.</summary>
    public int? TargetId { get; set; }
    public ExportFormat Format { get; set; }
    public bool IncludeSynopsis { get; set; }
    public bool IncludeNotes { get; set; }
    public HeadingStyle HeadingStyle { get; set; } = HeadingStyle.ChapterAndScene;
}

/// <summary>The produced file, ready to stream to the browser.</summary>
public record ExportResult(byte[] Content, string ContentType, string FileName);

// ── Format-neutral manuscript model ─────────────────────────────────────────

public record ExportManuscript(string Title, string? Subtitle, IReadOnlyList<ExportChapter> Chapters);

public record ExportChapter(int Id, string Title, string? Synopsis, IReadOnlyList<string> Notes, IReadOnlyList<ExportScene> Scenes);

public record ExportScene(int Id, string Title, string? Synopsis, string Markdown, IReadOnlyList<string> Notes);

// ── Parsed rich-text blocks (feeds DOCX + PDF renderers) ─────────────────────

public enum ExportBlockKind
{
    Paragraph,
    Heading1,
    Heading2,
    Heading3,
    BulletItem,
    NumberedItem,
    Quote,
    Rule
}

public record ExportRun(string Text, bool Bold, bool Italic);

public record ExportBlock(ExportBlockKind Kind, IReadOnlyList<ExportRun> Runs);
