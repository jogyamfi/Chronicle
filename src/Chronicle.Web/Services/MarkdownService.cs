using Markdig;

namespace Chronicle.Web.Services;

public interface IMarkdownService
{
    /// <summary>Renders Markdown to sanitized HTML (raw inline/block HTML is stripped to guard against XSS).</summary>
    string ToHtml(string? markdown);
}

public class MarkdownService : IMarkdownService
{
    // DisableHtml() removes raw HTML so user content cannot inject scripts/markup.
    private readonly MarkdownPipeline _pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .DisableHtml()
        .Build();

    public string ToHtml(string? markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return string.Empty;
        }

        return Markdown.ToHtml(markdown, _pipeline);
    }
}
