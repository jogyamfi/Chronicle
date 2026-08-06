using System.IO.Compression;
using System.Text;

namespace Chronicle.Web.Services;

/// <summary>Bundles the manuscript as a zip of Markdown files (one file per scene, foldered by chapter).</summary>
public static class MarkdownZipRenderer
{
    public static byte[] Render(ExportManuscript manuscript, ExportRequest request)
    {
        using var memory = new MemoryStream();
        using (var archive = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            // Top-level manuscript readme.
            var overview = new StringBuilder();
            overview.Append("# ").AppendLine(manuscript.Title);
            if (!string.IsNullOrWhiteSpace(manuscript.Subtitle))
            {
                overview.AppendLine().AppendLine(manuscript.Subtitle);
            }

            WriteEntry(archive, "README.md", overview.ToString());

            var chapterIndex = 0;
            foreach (var chapter in manuscript.Chapters)
            {
                chapterIndex++;
                var folder = $"{chapterIndex:D2}-{ExportService.Sanitize(chapter.Title)}";

                var sceneIndex = 0;
                foreach (var scene in chapter.Scenes)
                {
                    sceneIndex++;
                    var body = new StringBuilder();
                    body.Append("# ").AppendLine(chapter.Title);
                    body.AppendLine().Append("## ").AppendLine(scene.Title);

                    if (request.IncludeSynopsis && !string.IsNullOrWhiteSpace(scene.Synopsis))
                    {
                        body.AppendLine().Append("> **Synopsis:** ").AppendLine(scene.Synopsis.Trim());
                    }

                    body.AppendLine().AppendLine(scene.Markdown.Trim());

                    if (request.IncludeNotes && scene.Notes.Count > 0)
                    {
                        body.AppendLine().AppendLine("---").AppendLine().AppendLine("### Notes");
                        foreach (var note in scene.Notes)
                        {
                            body.AppendLine().AppendLine(note.Trim());
                        }
                    }

                    var fileName = $"{folder}/{sceneIndex:D2}-{ExportService.Sanitize(scene.Title)}.md";
                    WriteEntry(archive, fileName, body.ToString());
                }
            }
        }

        return memory.ToArray();
    }

    private static void WriteEntry(ZipArchive archive, string path, string content)
    {
        var entry = archive.CreateEntry(path, CompressionLevel.Optimal);
        using var stream = entry.Open();
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.Write(content);
    }
}
