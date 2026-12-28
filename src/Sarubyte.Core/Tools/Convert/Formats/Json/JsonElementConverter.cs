using System.Diagnostics;
using System.Text.Json;
using Sarubyte.Core.Shared.Warnings;
using Sarubyte.Core.Tools.Convert.Model;

namespace Sarubyte.Core.Tools.Convert.Formats.Json;

internal static class JsonElementConverter
{
    public static Node ToNode(JsonElement element, IWarningSink warnings) => element.ValueKind switch
    {
        JsonValueKind.Object => ToObject(element, warnings),
        JsonValueKind.Array => ToList(element, warnings),
        JsonValueKind.String => new StringNode(element.GetString()!),
        JsonValueKind.Number => new NumberNode(element.GetRawText()),
        JsonValueKind.True => new BoolNode(true),
        JsonValueKind.False => new BoolNode(false),
        JsonValueKind.Null => NullNode.Instance,
        _ => throw new UnreachableException($"Unexpected JSON value kind: {element.ValueKind}.")
    };

    private static ObjectNode ToObject(JsonElement element, IWarningSink warnings)
    {
        var properties = new List<Property>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var member in element.EnumerateObject())
        {
            if (!seen.Add(member.Name))
            {
                warnings.Report(new SarubyteWarning(
                    "json.duplicate-key",
                    $"Duplicate key \"{member.Name}\" found. Both entries were kept."));
            }

            properties.Add(new Property(member.Name, ToNode(member.Value, warnings)));
        }

        return new ObjectNode(properties);
    }

    private static ListNode ToList(JsonElement element, IWarningSink warnings)
    {
        var items = new List<Node>();

        foreach (var item in element.EnumerateArray())
            items.Add(ToNode(item, warnings));

        return new ListNode(items);
    }
}