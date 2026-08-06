using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Chronicle.Web.Services;

/// <summary>
/// Provider-agnostic helpers for tokenising queries and building highlighted, HTML-safe snippets.
/// Shared by <see cref="SearchService"/> and the per-provider <see cref="ISceneSearchProvider"/>s.
/// </summary>
public static class SearchText
{
    // Markers wrap matches; control characters that never occur in user text, so the surrounding
    // text can be HTML-encoded safely and the markers then swapped for <mark> tags.
    public const char MatchStart = '\u0002';
    public const char MatchEnd = '\u0003';

    /// <summary>Splits free text into a bounded list of alphanumeric search tokens.</summary>
    public static IReadOnlyList<string> Tokenize(string raw) =>
        Regex.Matches(raw, "[\\p{L}\\p{N}]+")
            .Select(m => m.Value)
            .Where(t => t.Length > 0)
            .Take(10)
            .ToList();

    /// <summary>HTML-encodes text and wraps any token (prefix) matches in &lt;mark&gt; tags.</summary>
    public static string HighlightTerms(string text, IReadOnlyList<string> tokens)
    {
        if (tokens.Count == 0 || string.IsNullOrEmpty(text))
        {
            return WebUtility.HtmlEncode(text);
        }

        var pattern = string.Join("|", tokens.Select(Regex.Escape));
        var marked = Regex.Replace(text, pattern, m => $"{MatchStart}{m.Value}{MatchEnd}", RegexOptions.IgnoreCase);
        return WebUtility.HtmlEncode(marked)
            .Replace(MatchStart.ToString(), "<mark>")
            .Replace(MatchEnd.ToString(), "</mark>");
    }

    /// <summary>HTML-encodes text that already contains match markers, preserving them as &lt;mark&gt; tags.</summary>
    public static string MarkersToHtml(string text)
    {
        var encoded = WebUtility.HtmlEncode(text);
        return encoded.Replace(MatchStart.ToString(), "<mark>").Replace(MatchEnd.ToString(), "</mark>");
    }

    /// <summary>Builds a highlighted, HTML-safe snippet around the first match of <paramref name="term"/> in arbitrary text.</summary>
    public static string MakeSnippetHtml(string text, string term)
    {
        const int radius = 60;
        var index = text.IndexOf(term, StringComparison.OrdinalIgnoreCase);
        int start = 0, matchLength = 0;
        if (index >= 0)
        {
            start = Math.Max(0, index - radius);
            matchLength = term.Length;
        }

        var end = index >= 0
            ? Math.Min(text.Length, index + matchLength + radius)
            : Math.Min(text.Length, radius * 2);

        var builder = new StringBuilder();
        if (start > 0)
        {
            builder.Append('…');
        }

        builder.Append(WebUtility.HtmlEncode(text[start..(index >= 0 ? index : end)]));
        if (index >= 0)
        {
            builder.Append("<mark>").Append(WebUtility.HtmlEncode(text.Substring(index, matchLength))).Append("</mark>");
            builder.Append(WebUtility.HtmlEncode(text[(index + matchLength)..end]));
        }

        if (end < text.Length)
        {
            builder.Append('…');
        }

        return builder.ToString();
    }

    /// <summary>Escapes LIKE wildcards so user input is matched literally (use with an ESCAPE '\' clause).</summary>
    public static string EscapeLike(string term) =>
        term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
