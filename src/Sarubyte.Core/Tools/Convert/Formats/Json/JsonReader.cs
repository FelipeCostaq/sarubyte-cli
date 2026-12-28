using System.Text.Json;
using Sarubyte.Core.Shared.Errors;
using Sarubyte.Core.Shared.Warnings;
using Sarubyte.Core.Tools.Convert.Model;

namespace Sarubyte.Core.Tools.Convert.Formats.Json;

public sealed class JsonReader : IFormatReader
{
    private const int MaxDepth = 64;

    private static readonly JsonDocumentOptions Options = new()
    {
        MaxDepth = MaxDepth,
        CommentHandling = JsonCommentHandling.Disallow,
        AllowTrailingCommas = false
    };

    private static ReadOnlySpan<byte> Utf8Bom => [0xEF, 0xBB, 0xBF];
    private static ReadOnlySpan<byte> Whitespace => " \t\r\n"u8;

    public DataFormat Format => DataFormat.Json;

    public async Task<Node> ReadAsync(
        Stream input,
        IWarningSink warnings,
        CancellationToken ct = default)
    {
        using var buffer = new MemoryStream();
        await input.CopyToAsync(buffer, ct);
        var json = buffer.GetBuffer().AsMemory(0, (int)buffer.Length);
        
        if (json.Span.StartsWith(Utf8Bom))
            json = json[Utf8Bom.Length..];

        if (json.Span.IndexOfAnyExcept(Whitespace) < 0)
            throw new DataFormatException("Invalid JSON: the input is empty.");

        try
        {
            using var document = JsonDocument.Parse(json, Options);
            return JsonElementConverter.ToNode(document.RootElement, warnings);
        }
        catch (JsonException ex)
        {
            throw new DataFormatException(JsonErrorFormatter.Format(ex, json), ex);
        }
        catch (InvalidOperationException ex)
        {
            throw new DataFormatException(
                "Invalid JSON: the text contains invalid UTF-8 or a broken Unicode escape.", ex);
        }
    }
}