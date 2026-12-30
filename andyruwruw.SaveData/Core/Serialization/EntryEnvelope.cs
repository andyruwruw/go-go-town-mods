using System;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GoGoTownMods.SaveData.Core.Serialization;

/// <summary>
/// Wraps mod typed saved data together with its version for storing: {"SaveDataEntry":1,"Version":N,"Value":...}.
///
/// Any other JSON is read as version 0, because the first test builds stored data without an envelope.
/// </summary>
public static class EntryEnvelope
{
    /// <summary>
    /// The member that marks JSON as an envelope.
    /// </summary>
    public const string MarkerName = "SaveDataEntry";

    /// <summary>
    /// The member that holds the mod's own data version.
    /// </summary>
    public const string VersionName = "Version";

    /// <summary>
    /// The member that holds the mod's data.
    /// </summary>
    public const string ValueName = "Value";

    /// <summary>
    /// The version of the envelope itself, not of the data in it.
    /// </summary>
    public const int FormatVersion = 1;

    /// <summary>
    /// The deepest an envelope may be nested: as deep as <see cref="SaveDataSerializer"/> can write, plus the envelope
    /// around it.
    /// </summary>
    private const int MaxDepth = SaveDataSerializer.MaxDepth + 1;

    /// <summary>
    /// The JSON settings for writing, which keep accented letters readable.
    /// </summary>
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        MaxDepth = MaxDepth,
    };

    /// <summary>
    /// The JSON settings for reading, as deep as envelopes can be written.
    /// </summary>
    private static readonly JsonDocumentOptions ReadOptions = new() { MaxDepth = MaxDepth };

    /// <summary>
    /// Puts a value into an envelope and returns it as JSON text.
    /// </summary>
    /// <param name="version">The mod's data version, from <see cref="SaveDataOptions{T}.Version"/>.</param>
    /// <param name="value">The serialized value.</param>
    public static string Wrap(
        int version,
        JsonNode value
    )
    {
        var envelope = new JsonObject
        {
            [MarkerName] = FormatVersion,
            [VersionName] = version,
            [ValueName] = Detached(value),
        };
        return envelope.ToJsonString(WriteOptions);
    }

    /// <summary>
    /// Reads an envelope, or any other JSON as version 0, and returns false when the text is not JSON.
    /// </summary>
    /// <param name="json">The stored text.</param>
    /// <param name="version">The mod's data version; 0 when the text is not an envelope or names no version.</param>
    /// <param name="value">The stored value, or null when it is a JSON null or missing.</param>
    public static bool TryUnwrap(
        string json,
        out int version,
        out JsonNode value
    )
    {
        version = 0;
        value = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            JsonNode root = JsonNode.Parse(
                json,
                null,
                ReadOptions
            );
            if (root is JsonObject envelope && envelope.TryGetPropertyValue(
                MarkerName,
                out JsonNode marker
            ) && marker is JsonValue)
            {
                version = envelope.TryGetPropertyValue(
                    VersionName,
                    out JsonNode stored
                ) && stored is JsonValue number && number.TryGetValue(out int parsed)
                    ? parsed
                    : 0;
                if (envelope.TryGetPropertyValue(
                    ValueName,
                    out JsonNode inner
                ))
                {
                    envelope.Remove(ValueName);
                    value = Detached(inner);
                }

                return true;
            }

            value = root;
            return true;
        }
        catch (Exception ex) when (ex is JsonException || ex is ArgumentException || ex is InvalidOperationException)
        {
            version = 0;
            value = null;
            return false;
        }
    }

    /// <summary>
    /// True when the text is valid JSON shaped like an envelope.
    /// </summary>
    /// <param name="json">The text to test.</param>
    public static bool IsEnvelope(string json)
    {
        if (string.IsNullOrEmpty(json) || json.IndexOf(
            MarkerName,
            StringComparison.Ordinal
        ) < 0)
        {
            return false;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty(
                    MarkerName,
                    out JsonElement marker
                )
                && marker.ValueKind == JsonValueKind.Number;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Returns a node that can be put into another document, copied if it already belongs to one.
    /// </summary>
    /// <param name="node">The node to use.</param>
    private static JsonNode Detached(JsonNode node)
    {
        return node == null || node.Parent == null ? node : JsonNode.Parse(
            node.ToJsonString(),
            null,
            ReadOptions
        );
    }
}
