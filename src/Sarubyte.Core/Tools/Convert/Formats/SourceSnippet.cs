using System.Text;

namespace Sarubyte.Core.Tools.Convert.Formats;

internal sealed record SourceSnippet(int Column, string Text)
{
    private const int ContextChars = 40;

    public static SourceSnippet? FromUtf8(ReadOnlySpan<byte> source, long line, long byteColumn)
    {
        if (!TryGetLine(source, line, out var lineBytes))
            return null;

        var text = Encoding.UTF8.GetString(lineBytes).TrimEnd('\r').Replace('\t', ' ');

        var prefixLength = (int)Math.Min(byteColumn, lineBytes.Length);
        var column = Math.Min(Encoding.UTF8.GetString(lineBytes[..prefixLength]).Length, text.Length);

        var start = Math.Max(0, column - ContextChars);
        var end = Math.Min(text.Length, column + ContextChars);

        var before = start > 0 ? "..." : "";
        var after = end < text.Length ? "..." : "";
        var caretOffset = before.Length + (column - start);

        var label = (line + 1).ToString();
        var padding = new string(' ', label.Length);

        var rendered =
            $"{label} | {before}{text[start..end]}{after}{Environment.NewLine}" +
            $"{padding} | {new string(' ', caretOffset)}^";

        return new SourceSnippet(column + 1, rendered);
    }

    private static bool TryGetLine(ReadOnlySpan<byte> source, long line, out ReadOnlySpan<byte> result)
    {
        var current = source;

        for (long i = 0; i < line; i++)
        {
            var newline = current.IndexOf((byte)'\n');
            if (newline < 0)
            {
                result = default;
                return false;
            }

            current = current[(newline + 1)..];
        }

        var end = current.IndexOf((byte)'\n');
        result = end < 0 ? current : current[..end];
        return true;
    }
}