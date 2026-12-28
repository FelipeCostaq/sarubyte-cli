using System.Text.Json;

namespace Sarubyte.Core.Tools.Convert.Formats.Json;

internal static class JsonErrorFormatter
{
    public static string Format(JsonException error, ReadOnlyMemory<byte> source)
    {
        var reason = ExtractReason(error.Message);

        if (error.LineNumber is not { } line
            || error.BytePositionInLine is not { } byteColumn
            || SourceSnippet.FromUtf8(source.Span, line, byteColumn) is not { } snippet)
        {
            return $"Invalid JSON: {reason}";
        }

        return $"Invalid JSON at line {line + 1}, column {snippet.Column}: {reason}" +
               $"{Environment.NewLine}{Environment.NewLine}{snippet.Text}";
    }
    
    private static string ExtractReason(string message)
    {
        var cut = message.IndexOf(" Path:", StringComparison.Ordinal);
        if (cut < 0) cut = message.IndexOf(" LineNumber:", StringComparison.Ordinal);

        var reason = cut < 0 ? message : message[..cut];
        
        return reason.Replace(" Change the reader options.", "").Trim();
    }
}