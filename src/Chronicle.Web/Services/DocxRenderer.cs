using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace Chronicle.Web.Services;

/// <summary>Renders the manuscript to a Word (.docx) document via direct run formatting.</summary>
public static class DocxRenderer
{
    public static byte[] Render(ExportManuscript manuscript, ExportRequest request)
    {
        using var memory = new MemoryStream();
        using (var document = WordprocessingDocument.Create(memory, WordprocessingDocumentType.Document))
        {
            var main = document.AddMainDocumentPart();
            main.Document = new Document();
            var body = main.Document.AppendChild(new Body());

            // Title page.
            body.AppendChild(TitleParagraph(manuscript.Title));
            if (!string.IsNullOrWhiteSpace(manuscript.Subtitle))
            {
                body.AppendChild(HeadingParagraph(manuscript.Subtitle, 28, JustificationValues.Center, false));
            }

            var firstChapter = true;
            foreach (var chapter in manuscript.Chapters)
            {
                body.AppendChild(HeadingParagraph(chapter.Title, 36, JustificationValues.Left, pageBreakBefore: !firstChapter));
                firstChapter = false;

                if (request.IncludeSynopsis && !string.IsNullOrWhiteSpace(chapter.Synopsis))
                {
                    body.AppendChild(SynopsisParagraph(chapter.Synopsis));
                }

                var firstScene = true;
                foreach (var scene in chapter.Scenes)
                {
                    if (request.HeadingStyle == HeadingStyle.ChapterAndScene)
                    {
                        body.AppendChild(HeadingParagraph(scene.Title, 28, JustificationValues.Left, false));
                    }
                    else if (!firstScene)
                    {
                        body.AppendChild(HeadingParagraph("* * *", 24, JustificationValues.Center, false));
                    }

                    firstScene = false;

                    if (request.IncludeSynopsis && !string.IsNullOrWhiteSpace(scene.Synopsis))
                    {
                        body.AppendChild(SynopsisParagraph(scene.Synopsis));
                    }

                    foreach (var block in MarkdownBlockParser.Parse(scene.Markdown))
                    {
                        body.AppendChild(BlockParagraph(block));
                    }

                    if (request.IncludeNotes && scene.Notes.Count > 0)
                    {
                        body.AppendChild(HeadingParagraph("Notes", 24, JustificationValues.Left, false));
                        foreach (var note in scene.Notes)
                        {
                            foreach (var block in MarkdownBlockParser.Parse(note))
                            {
                                body.AppendChild(BlockParagraph(block));
                            }
                        }
                    }
                }
            }
        }

        return memory.ToArray();
    }

    private static Paragraph TitleParagraph(string text)
    {
        var run = new Run(new RunProperties(new Bold(), new FontSize { Val = "48" }), new Text(text) { Space = SpaceProcessingModeValues.Preserve });
        return new Paragraph(new ParagraphProperties(new Justification { Val = JustificationValues.Center }, new SpacingBetweenLines { After = "240" }), run);
    }

    private static Paragraph HeadingParagraph(string text, int halfPoints, JustificationValues justify, bool pageBreakBefore)
    {
        var props = new ParagraphProperties(
            new Justification { Val = justify },
            new SpacingBetweenLines { Before = "240", After = "120" });
        if (pageBreakBefore)
        {
            props.PrependChild(new PageBreakBefore());
        }

        var run = new Run(new RunProperties(new Bold(), new FontSize { Val = halfPoints.ToString() }), new Text(text) { Space = SpaceProcessingModeValues.Preserve });
        return new Paragraph(props, run);
    }

    private static Paragraph SynopsisParagraph(string text)
    {
        var props = new ParagraphProperties(new Indentation { Left = "480" }, new SpacingBetweenLines { After = "120" });
        var run = new Run(new RunProperties(new Italic(), new Color { Val = "555555" }), new Text($"Synopsis: {text.Trim()}") { Space = SpaceProcessingModeValues.Preserve });
        return new Paragraph(props, run);
    }

    private static Paragraph BlockParagraph(ExportBlock block)
    {
        switch (block.Kind)
        {
            case ExportBlockKind.Heading1:
                return RichParagraph(block.Runs, bold: true, size: 32, before: "160", after: "80");
            case ExportBlockKind.Heading2:
                return RichParagraph(block.Runs, bold: true, size: 28, before: "140", after: "80");
            case ExportBlockKind.Heading3:
                return RichParagraph(block.Runs, bold: true, size: 24, before: "120", after: "80");
            case ExportBlockKind.BulletItem:
                return RichParagraph(block.Runs, prefix: "•  ", indent: "480");
            case ExportBlockKind.NumberedItem:
                return RichParagraph(block.Runs, prefix: "–  ", indent: "480");
            case ExportBlockKind.Quote:
                return RichParagraph(block.Runs, italic: true, indent: "480");
            case ExportBlockKind.Rule:
                return new Paragraph(
                    new ParagraphProperties(new Justification { Val = JustificationValues.Center }, new SpacingBetweenLines { Before = "120", After = "120" }),
                    new Run(new Text("* * *") { Space = SpaceProcessingModeValues.Preserve }));
            default:
                return RichParagraph(block.Runs, after: "120");
        }
    }

    private static Paragraph RichParagraph(
        IReadOnlyList<ExportRun> runs,
        bool bold = false,
        bool italic = false,
        int? size = null,
        string? before = null,
        string? after = null,
        string? indent = null,
        string? prefix = null)
    {
        var props = new ParagraphProperties();
        if (before is not null || after is not null)
        {
            props.AppendChild(new SpacingBetweenLines { Before = before ?? "0", After = after ?? "0" });
        }
        if (indent is not null)
        {
            props.AppendChild(new Indentation { Left = indent });
        }

        var paragraph = new Paragraph(props);

        if (prefix is not null)
        {
            paragraph.AppendChild(new Run(new Text(prefix) { Space = SpaceProcessingModeValues.Preserve }));
        }

        if (runs.Count == 0)
        {
            paragraph.AppendChild(new Run(new Text(string.Empty)));
            return paragraph;
        }

        foreach (var run in runs)
        {
            if (run.Text == "\n")
            {
                paragraph.AppendChild(new Run(new Break()));
                continue;
            }

            var runProps = new RunProperties();
            if (bold || run.Bold)
            {
                runProps.AppendChild(new Bold());
            }
            if (italic || run.Italic)
            {
                runProps.AppendChild(new Italic());
            }
            if (size is int s)
            {
                runProps.AppendChild(new FontSize { Val = s.ToString() });
            }

            var wordRun = new Run();
            if (runProps.HasChildren)
            {
                wordRun.AppendChild(runProps);
            }

            wordRun.AppendChild(new Text(run.Text) { Space = SpaceProcessingModeValues.Preserve });
            paragraph.AppendChild(wordRun);
        }

        return paragraph;
    }
}
