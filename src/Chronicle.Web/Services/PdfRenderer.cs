using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Chronicle.Web.Services;

/// <summary>Renders the manuscript to a print-ready PDF using QuestPDF.</summary>
public static class PdfRenderer
{
    public static byte[] Render(ExportManuscript manuscript, ExportRequest request)
    {
        return Document.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2.2f, Unit.Centimetre);
                page.DefaultTextStyle(t => t.FontSize(11).LineHeight(1.35f));

                page.Footer().AlignCenter().Text(t =>
                {
                    t.CurrentPageNumber();
                    t.Span(" / ");
                    t.TotalPages();
                });

                page.Content().Column(column =>
                {
                    column.Item().PaddingBottom(6).Text(manuscript.Title).FontSize(26).Bold();
                    if (!string.IsNullOrWhiteSpace(manuscript.Subtitle))
                    {
                        column.Item().PaddingBottom(12).Text(manuscript.Subtitle).FontSize(15).Italic();
                    }

                    var firstChapter = true;
                    foreach (var chapter in manuscript.Chapters)
                    {
                        if (!firstChapter)
                        {
                            column.Item().PageBreak();
                        }

                        firstChapter = false;

                        column.Item().PaddingTop(6).PaddingBottom(6).Text(chapter.Title).FontSize(19).Bold();

                        if (request.IncludeSynopsis && !string.IsNullOrWhiteSpace(chapter.Synopsis))
                        {
                            SynopsisItem(column, chapter.Synopsis);
                        }

                        var firstScene = true;
                        foreach (var scene in chapter.Scenes)
                        {
                            if (request.HeadingStyle == HeadingStyle.ChapterAndScene)
                            {
                                column.Item().PaddingTop(8).PaddingBottom(4).Text(scene.Title).FontSize(14).Bold();
                            }
                            else if (!firstScene)
                            {
                                column.Item().PaddingVertical(8).AlignCenter().Text("* * *");
                            }

                            firstScene = false;

                            if (request.IncludeSynopsis && !string.IsNullOrWhiteSpace(scene.Synopsis))
                            {
                                SynopsisItem(column, scene.Synopsis);
                            }

                            foreach (var block in MarkdownBlockParser.Parse(scene.Markdown))
                            {
                                RenderBlock(column, block);
                            }

                            if (request.IncludeNotes && scene.Notes.Count > 0)
                            {
                                column.Item().PaddingTop(8).Text("Notes").FontSize(12).Bold();
                                foreach (var note in scene.Notes)
                                {
                                    foreach (var block in MarkdownBlockParser.Parse(note))
                                    {
                                        RenderBlock(column, block);
                                    }
                                }
                            }
                        }
                    }
                });
            });
        }).GeneratePdf();
    }

    private static void SynopsisItem(ColumnDescriptor column, string text)
    {
        column.Item().PaddingBottom(6).PaddingLeft(10)
            .BorderLeft(2).BorderColor(Colors.Grey.Medium).PaddingLeft(8)
            .Text($"Synopsis: {text.Trim()}").Italic().FontColor(Colors.Grey.Darken1);
    }

    private static void RenderBlock(ColumnDescriptor column, ExportBlock block)
    {
        switch (block.Kind)
        {
            case ExportBlockKind.Heading1:
                Rich(column.Item().PaddingTop(6).PaddingBottom(3), block.Runs, size: 16, forceBold: true);
                break;
            case ExportBlockKind.Heading2:
                Rich(column.Item().PaddingTop(5).PaddingBottom(3), block.Runs, size: 14, forceBold: true);
                break;
            case ExportBlockKind.Heading3:
                Rich(column.Item().PaddingTop(4).PaddingBottom(2), block.Runs, size: 12, forceBold: true);
                break;
            case ExportBlockKind.BulletItem:
                Rich(column.Item().PaddingLeft(14).PaddingBottom(2), block.Runs, prefix: "•  ");
                break;
            case ExportBlockKind.NumberedItem:
                Rich(column.Item().PaddingLeft(14).PaddingBottom(2), block.Runs, prefix: "–  ");
                break;
            case ExportBlockKind.Quote:
                Rich(column.Item().PaddingLeft(12).PaddingBottom(4).BorderLeft(2).BorderColor(Colors.Grey.Lighten1).PaddingLeft(8), block.Runs, forceItalic: true);
                break;
            case ExportBlockKind.Rule:
                column.Item().PaddingVertical(6).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                break;
            default:
                Rich(column.Item().PaddingBottom(6), block.Runs);
                break;
        }
    }

    private static void Rich(
        IContainer container,
        IReadOnlyList<ExportRun> runs,
        float? size = null,
        bool forceBold = false,
        bool forceItalic = false,
        string? prefix = null)
    {
        if (runs.Count == 0 && prefix is null)
        {
            container.Text(string.Empty);
            return;
        }

        container.Text(text =>
        {
            if (prefix is not null)
            {
                var p = text.Span(prefix);
                if (size is float ps)
                {
                    p.FontSize(ps);
                }
            }

            foreach (var run in runs)
            {
                var span = text.Span(run.Text == "\n" ? "\n" : run.Text);
                if (size is float s)
                {
                    span.FontSize(s);
                }
                if (forceBold || run.Bold)
                {
                    span.Bold();
                }
                if (forceItalic || run.Italic)
                {
                    span.Italic();
                }
            }
        });
    }
}
