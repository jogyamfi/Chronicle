using Chronicle.Web.Services;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Chronicle.Web.TagHelpers;

/// <summary>
/// Renders Markdown to sanitized HTML. Usage:
/// <c>&lt;markdown content="@Model.Text"&gt;&lt;/markdown&gt;</c> or
/// <c>&lt;markdown&gt;# Inline markdown&lt;/markdown&gt;</c>.
/// </summary>
[HtmlTargetElement("markdown")]
public class MarkdownTagHelper : TagHelper
{
    private readonly IMarkdownService _markdown;

    public MarkdownTagHelper(IMarkdownService markdown)
    {
        _markdown = markdown;
    }

    /// <summary>Markdown source. When omitted, the element's inner content is used.</summary>
    public string? Content { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var source = Content;
        if (source is null)
        {
            var child = await output.GetChildContentAsync();
            source = child.GetContent();
        }

        output.TagName = "div";
        output.Attributes.SetAttribute("class", MergeClass(output));
        output.Content.SetHtmlContent(new HtmlString(_markdown.ToHtml(source)));
    }

    private static string MergeClass(TagHelperOutput output)
    {
        var existing = output.Attributes.TryGetAttribute("class", out var attr)
            ? attr.Value?.ToString()
            : null;
        return string.IsNullOrWhiteSpace(existing) ? "markdown-body" : $"markdown-body {existing}";
    }
}
