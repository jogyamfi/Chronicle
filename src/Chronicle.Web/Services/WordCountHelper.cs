namespace Chronicle.Web.Services;

public static class WordCountHelper
{
    private static readonly char[] Separators = { ' ', '\t', '\n', '\r', '\f', '\v' };

    /// <summary>Counts whitespace-delimited words in the supplied text.</summary>
    public static int Count(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return 0;
        }

        return text.Split(Separators, StringSplitOptions.RemoveEmptyEntries).Length;
    }
}
