using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Markdig;

namespace Chronicle.Web.Services;

/// <summary>
/// Renders the manuscript to an EPUB (a zip of XHTML chapters plus OPF/NCX manifests).
/// Uses the Scene Markdown → Markdig HTML pipeline for the reading content.
/// </summary>
public static class EpubRenderer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .DisableHtml()
        .Build();

    private const string Css = "body{font-family:serif;line-height:1.5;margin:5%;}" +
        "h1{text-align:center;margin:1em 0;}h2{margin:1.2em 0 .4em;}" +
        ".synopsis{font-style:italic;color:#555;border-left:3px solid #ccc;padding-left:.6em;margin:.6em 0;}" +
        ".notes{border-top:1px solid #ccc;margin-top:1.5em;padding-top:.5em;font-size:.9em;color:#444;}" +
        "hr{border:none;text-align:center;margin:1.2em 0;}hr:after{content:'* * *';}";

    public static byte[] Render(ExportManuscript manuscript, ExportRequest request)
    {
        var bookId = "urn:uuid:" + DeterministicGuid(manuscript.Title);
        var chapters = manuscript.Chapters;

        using var memory = new MemoryStream();
        using (var archive = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            // mimetype must be the first entry and stored uncompressed.
            var mimeEntry = archive.CreateEntry("mimetype", CompressionLevel.NoCompression);
            using (var s = mimeEntry.Open())
            using (var w = new StreamWriter(s, new UTF8Encoding(false)))
            {
                w.Write("application/epub+zip");
            }

            WriteEntry(archive, "META-INF/container.xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" +
                "<container version=\"1.0\" xmlns=\"urn:oasis:names:tc:opendocument:xmlns:container\">\n" +
                "  <rootfiles>\n" +
                "    <rootfile full-path=\"OEBPS/content.opf\" media-type=\"application/oebps-package+xml\"/>\n" +
                "  </rootfiles>\n" +
                "</container>");

            WriteEntry(archive, "OEBPS/style.css", Css);

            // Title page.
            var titleHtml = new StringBuilder();
            titleHtml.Append("<h1>").Append(Xml(manuscript.Title)).Append("</h1>");
            if (!string.IsNullOrWhiteSpace(manuscript.Subtitle))
            {
                titleHtml.Append("<p style=\"text-align:center;font-style:italic;\">").Append(Xml(manuscript.Subtitle)).Append("</p>");
            }

            WriteEntry(archive, "OEBPS/title.xhtml", XhtmlDocument("Title", titleHtml.ToString()));

            // Chapter documents.
            var chapterFiles = new List<(string Id, string File, string Title)>();
            var index = 0;
            foreach (var chapter in chapters)
            {
                index++;
                var file = $"chapter{index}.xhtml";
                var id = $"chapter{index}";
                chapterFiles.Add((id, file, chapter.Title));

                var body = new StringBuilder();
                body.Append("<h1>").Append(Xml(chapter.Title)).Append("</h1>");

                if (request.IncludeSynopsis && !string.IsNullOrWhiteSpace(chapter.Synopsis))
                {
                    body.Append("<p class=\"synopsis\">").Append(Xml(chapter.Synopsis.Trim())).Append("</p>");
                }

                foreach (var scene in chapter.Scenes)
                {
                    if (request.HeadingStyle == HeadingStyle.ChapterAndScene)
                    {
                        body.Append("<h2>").Append(Xml(scene.Title)).Append("</h2>");
                    }
                    else
                    {
                        body.Append("<hr/>");
                    }

                    if (request.IncludeSynopsis && !string.IsNullOrWhiteSpace(scene.Synopsis))
                    {
                        body.Append("<p class=\"synopsis\">").Append(Xml(scene.Synopsis.Trim())).Append("</p>");
                    }

                    body.Append(Markdown.ToHtml(scene.Markdown ?? string.Empty, Pipeline));

                    if (request.IncludeNotes && scene.Notes.Count > 0)
                    {
                        body.Append("<div class=\"notes\"><h3>Notes</h3>");
                        foreach (var note in scene.Notes)
                        {
                            body.Append(Markdown.ToHtml(note, Pipeline));
                        }

                        body.Append("</div>");
                    }
                }

                WriteEntry(archive, $"OEBPS/{file}", XhtmlDocument(chapter.Title, body.ToString()));
            }

            WriteEntry(archive, "OEBPS/content.opf", BuildOpf(manuscript, bookId, chapterFiles));
            WriteEntry(archive, "OEBPS/toc.ncx", BuildNcx(manuscript, bookId, chapterFiles));
        }

        return memory.ToArray();
    }

    private static string BuildOpf(ExportManuscript manuscript, string bookId, List<(string Id, string File, string Title)> chapters)
    {
        var manifest = new StringBuilder();
        manifest.Append("    <item id=\"ncx\" href=\"toc.ncx\" media-type=\"application/x-dtbncx+xml\"/>\n");
        manifest.Append("    <item id=\"css\" href=\"style.css\" media-type=\"text/css\"/>\n");
        manifest.Append("    <item id=\"title\" href=\"title.xhtml\" media-type=\"application/xhtml+xml\"/>\n");
        foreach (var (id, file, _) in chapters)
        {
            manifest.Append($"    <item id=\"{id}\" href=\"{file}\" media-type=\"application/xhtml+xml\"/>\n");
        }

        var spine = new StringBuilder();
        spine.Append("    <itemref idref=\"title\"/>\n");
        foreach (var (id, _, _) in chapters)
        {
            spine.Append($"    <itemref idref=\"{id}\"/>\n");
        }

        return "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" +
            "<package xmlns=\"http://www.idpf.org/2007/opf\" version=\"2.0\" unique-identifier=\"BookId\">\n" +
            "  <metadata xmlns:dc=\"http://purl.org/dc/elements/1.1/\" xmlns:opf=\"http://www.idpf.org/2007/opf\">\n" +
            $"    <dc:title>{Xml(manuscript.Title)}</dc:title>\n" +
            "    <dc:language>en</dc:language>\n" +
            $"    <dc:identifier id=\"BookId\">{Xml(bookId)}</dc:identifier>\n" +
            "  </metadata>\n" +
            "  <manifest>\n" + manifest +
            "  </manifest>\n" +
            "  <spine toc=\"ncx\">\n" + spine +
            "  </spine>\n" +
            "</package>";
    }

    private static string BuildNcx(ExportManuscript manuscript, string bookId, List<(string Id, string File, string Title)> chapters)
    {
        var points = new StringBuilder();
        var order = 1;
        points.Append(
            $"    <navPoint id=\"nav-title\" playOrder=\"{order++}\">\n" +
            $"      <navLabel><text>Title</text></navLabel>\n" +
            "      <content src=\"title.xhtml\"/>\n" +
            "    </navPoint>\n");

        foreach (var (id, file, title) in chapters)
        {
            points.Append(
                $"    <navPoint id=\"nav-{id}\" playOrder=\"{order++}\">\n" +
                $"      <navLabel><text>{Xml(title)}</text></navLabel>\n" +
                $"      <content src=\"{file}\"/>\n" +
                "    </navPoint>\n");
        }

        return "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" +
            "<ncx xmlns=\"http://www.daisy.org/z3986/2005/ncx/\" version=\"2005-1\">\n" +
            "  <head>\n" +
            $"    <meta name=\"dtb:uid\" content=\"{Xml(bookId)}\"/>\n" +
            "  </head>\n" +
            $"  <docTitle><text>{Xml(manuscript.Title)}</text></docTitle>\n" +
            "  <navMap>\n" + points +
            "  </navMap>\n" +
            "</ncx>";
    }

    private static string XhtmlDocument(string title, string body) =>
        "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" +
        "<!DOCTYPE html>\n" +
        "<html xmlns=\"http://www.w3.org/1999/xhtml\">\n" +
        "<head>\n" +
        $"  <title>{Xml(title)}</title>\n" +
        "  <link rel=\"stylesheet\" type=\"text/css\" href=\"style.css\"/>\n" +
        "</head>\n" +
        $"<body>\n{body}\n</body>\n</html>";

    private static void WriteEntry(ZipArchive archive, string path, string content)
    {
        var entry = archive.CreateEntry(path, CompressionLevel.Optimal);
        using var stream = entry.Open();
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.Write(content);
    }

    private static string Xml(string? value) =>
        System.Security.SecurityElement.Escape(value ?? string.Empty) ?? string.Empty;

    private static string DeterministicGuid(string input)
    {
        var bytes = MD5.HashData(Encoding.UTF8.GetBytes(input));
        return new Guid(bytes).ToString();
    }
}
