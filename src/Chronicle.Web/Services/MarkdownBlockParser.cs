using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Chronicle.Web.Services;

/// <summary>
/// Flattens Scene Markdown into a small set of format-neutral <see cref="ExportBlock"/>s
/// (headings, paragraphs, list items, quotes, rules) that the DOCX and PDF renderers share.
/// </summary>
public static class MarkdownBlockParser
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .DisableHtml()
        .Build();

    public static IReadOnlyList<ExportBlock> Parse(string? markdown)
    {
        var result = new List<ExportBlock>();
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return result;
        }

        var document = Markdown.Parse(markdown, Pipeline);
        foreach (var block in document)
        {
            AppendBlock(block, result, false, false);
        }

        return result;
    }

    private static void AppendBlock(Block block, List<ExportBlock> output, bool bold, bool italic)
    {
        switch (block)
        {
            case HeadingBlock heading:
                var kind = heading.Level switch
                {
                    1 => ExportBlockKind.Heading1,
                    2 => ExportBlockKind.Heading2,
                    _ => ExportBlockKind.Heading3
                };
                output.Add(new ExportBlock(kind, CollectRuns(heading.Inline, bold, italic)));
                break;

            case ParagraphBlock paragraph:
                output.Add(new ExportBlock(ExportBlockKind.Paragraph, CollectRuns(paragraph.Inline, bold, italic)));
                break;

            case QuoteBlock quote:
                foreach (var child in quote)
                {
                    if (child is LeafBlock leaf)
                    {
                        output.Add(new ExportBlock(ExportBlockKind.Quote, CollectRuns(leaf.Inline, bold, italic)));
                    }
                    else
                    {
                        AppendBlock(child, output, bold, italic);
                    }
                }
                break;

            case ListBlock list:
                var numbered = list.IsOrdered;
                foreach (var item in list)
                {
                    if (item is not ListItemBlock listItem)
                    {
                        continue;
                    }

                    foreach (var itemChild in listItem)
                    {
                        if (itemChild is LeafBlock leaf)
                        {
                            var itemKind = numbered ? ExportBlockKind.NumberedItem : ExportBlockKind.BulletItem;
                            output.Add(new ExportBlock(itemKind, CollectRuns(leaf.Inline, bold, italic)));
                        }
                        else
                        {
                            AppendBlock(itemChild, output, bold, italic);
                        }
                    }
                }
                break;

            case ThematicBreakBlock:
                output.Add(new ExportBlock(ExportBlockKind.Rule, Array.Empty<ExportRun>()));
                break;

            case CodeBlock code:
                var text = string.Join('\n', code.Lines.Lines.Select(l => l.ToString()).Where(l => l != null));
                output.Add(new ExportBlock(ExportBlockKind.Paragraph, new[] { new ExportRun(text, false, false) }));
                break;

            case ContainerBlock container:
                foreach (var child in container)
                {
                    AppendBlock(child, output, bold, italic);
                }
                break;

            case LeafBlock leafBlock when leafBlock.Inline is not null:
                output.Add(new ExportBlock(ExportBlockKind.Paragraph, CollectRuns(leafBlock.Inline, bold, italic)));
                break;
        }
    }

    private static IReadOnlyList<ExportRun> CollectRuns(ContainerInline? container, bool bold, bool italic)
    {
        var runs = new List<ExportRun>();
        if (container is not null)
        {
            foreach (var inline in container)
            {
                AppendInline(inline, runs, bold, italic);
            }
        }

        return runs;
    }

    private static void AppendInline(Inline inline, List<ExportRun> runs, bool bold, bool italic)
    {
        switch (inline)
        {
            case LiteralInline literal:
                runs.Add(new ExportRun(literal.Content.ToString(), bold, italic));
                break;

            case CodeInline code:
                runs.Add(new ExportRun(code.Content, bold, italic));
                break;

            case EmphasisInline emphasis:
                var isBold = emphasis.DelimiterCount >= 2;
                var childBold = bold || isBold;
                var childItalic = italic || !isBold;
                foreach (var child in emphasis)
                {
                    AppendInline(child, runs, childBold, childItalic);
                }
                break;

            case LineBreakInline:
                runs.Add(new ExportRun("\n", bold, italic));
                break;

            case LinkInline link:
                foreach (var child in link)
                {
                    AppendInline(child, runs, bold, italic);
                }
                break;

            case ContainerInline containerInline:
                foreach (var child in containerInline)
                {
                    AppendInline(child, runs, bold, italic);
                }
                break;

            case LeafInline leaf:
                var s = leaf.ToString();
                if (!string.IsNullOrEmpty(s))
                {
                    runs.Add(new ExportRun(s, bold, italic));
                }
                break;
        }
    }
}
