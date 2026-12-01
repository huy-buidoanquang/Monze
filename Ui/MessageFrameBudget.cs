using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mezon.Net.Client;
using Mezon.Net.Models;

namespace Monze.Ui;

public static class MessageFrameBudget
{
    public const int FrameBytes = 4096;
    public const int ContentBytes = 3584;
    private const int MentionBytesEach = 64;
    private const string Ellipsis = "…";
    private static readonly JsonSerializerOptions Wire = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static int Bytes(string? value) => string.IsNullOrEmpty(value) ? 0 : Encoding.UTF8.GetByteCount(value);

    public static int WireBytes(MessageContent content) => Bytes(Compact(content.ToJson()));

    public static int TextBytes(string value) => JsonEncodedText.Encode(value, Wire.Encoder).EncodedUtf8Bytes.Length;

    public static int MentionBytes(IReadOnlyList<MessageMentionParams>? mentions)
    {
        var total = 0;
        for (var i = 0; i < (mentions?.Count ?? 0); i++)
        {
            total += MentionBytesEach + Bytes(mentions![i].Username) + Bytes(mentions[i].Rolename);
        }

        return total;
    }

    public static MessageContent Fit(MessageContent content, int maxBytes = ContentBytes)
        => Fit(content, maxBytes, out _);

    public static MessageContent Fit(MessageContent content, int maxBytes, out int? textLength)
    {
        textLength = null;
        var json = content.ToJson();
        if (Bytes(json) <= maxBytes)
        {
            return content;
        }

        var root = JsonNode.Parse(json) as JsonObject
            ?? throw new InvalidOperationException("The message content is not a JSON object.");
        while (true)
        {
            json = root.ToJsonString(Wire);
            var excess = Bytes(json) - maxBytes;
            if (excess <= 0)
            {
                return MessageContent.Parse(json);
            }

            if (!TrimLongest(root, excess, ref textLength))
            {
                throw new InvalidOperationException(
                    $"The message is {Bytes(json)} bytes and cannot be shortened to the {maxBytes}-byte frame budget.");
            }
        }
    }

    public static IReadOnlyList<string> Split(string text, int maxBytes)
    {
        var parts = new List<string>();
        var rest = text;
        while (TextBytes(rest) > maxBytes)
        {
            var length = Math.Max(1, FittingLength(rest, maxBytes));
            var window = Math.Min(length, 200);
            var breakAt = rest.LastIndexOfAny(['\n', ' '], length - 1, window);
            if (breakAt > length / 2)
            {
                length = breakAt + 1;
            }

            parts.Add(rest[..length].TrimEnd());
            rest = rest[length..].TrimStart();
        }

        if (rest.Length > 0 || parts.Count == 0)
        {
            parts.Add(rest);
        }

        return parts;
    }

    private static string Compact(string json)
        => JsonNode.Parse(json) is JsonObject root ? root.ToJsonString(Wire) : json;

    private static bool TrimLongest(JsonObject root, int excess, ref int? textLength)
    {
        JsonObject? owner = null;
        string? key = null;
        string? longest = null;
        var longestBytes = 0;
        Consider(root, "t");
        if (root["embed"] is JsonArray embeds)
        {
            foreach (var embed in embeds.OfType<JsonObject>())
            {
                Consider(embed, "description");
                if (embed["fields"] is JsonArray fields)
                {
                    foreach (var field in fields.OfType<JsonObject>())
                    {
                        Consider(field, "value");
                    }
                }
            }
        }

        if (owner is null || key is null || longest is null)
        {
            return false;
        }

        var trimmed = Trim(longest, longestBytes - excess);
        owner[key] = trimmed;
        if (ReferenceEquals(owner, root))
        {
            textLength = trimmed.Length;
            DropRangesBeyond(root, trimmed.Length);
        }

        return true;

        void Consider(JsonObject node, string name)
        {
            if (node[name] is JsonValue value
                && value.TryGetValue<string>(out var text)
                && TextBytes(text) is var bytes
                && bytes > longestBytes)
            {
                owner = node;
                key = name;
                longest = text;
                longestBytes = bytes;
            }
        }
    }

    private static string Trim(string value, int maxTextBytes)
    {
        var budget = maxTextBytes - TextBytes(Ellipsis);
        return budget <= 0
            ? string.Empty
            : value[..FittingLength(value, budget)].TrimEnd() + Ellipsis;
    }

    private static int FittingLength(string value, int maxTextBytes)
    {
        var low = 0;
        var high = value.Length;
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            if (TextBytes(value[..middle]) <= maxTextBytes)
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        if (low > 0 && low < value.Length && char.IsHighSurrogate(value[low - 1]))
        {
            low--;
        }

        return low;
    }

    private static void DropRangesBeyond(JsonObject root, int length)
    {
        foreach (var (_, node) in root.ToList())
        {
            if (node is not JsonArray items)
            {
                continue;
            }

            for (var i = items.Count - 1; i >= 0; i--)
            {
                if (items[i] is JsonObject item
                    && item["e"] is JsonValue end
                    && end.TryGetValue<int>(out var endIndex)
                    && endIndex > length)
                {
                    items.RemoveAt(i);
                }
            }
        }
    }
}
