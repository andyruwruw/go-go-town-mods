using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using GoGoTownMods.SaveData.Core.Serialization;

namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// Reads and writes the mod data inside an old <see cref="ModDataBlock"/>, by mod ID.
///
/// JSON is written as JSON, so people can read it, and any other text as a string.
/// </summary>
public sealed class EntriesJsonConverter : JsonConverter<Dictionary<string, string>>
{
    /// <summary>
    /// Writes one mod's saved data: typed data as the JSON it already is, any other text as a JSON string.
    /// </summary>
    /// <param name="writer">The JSON writer, right after the property name.</param>
    /// <param name="data">The data to write, or null for a JSON null.</param>
    internal static void WriteData(
        Utf8JsonWriter writer,
        string data
    )
    {
        if (data != null && EntryEnvelope.IsEnvelope(data))
        {
            using JsonDocument document = JsonDocument.Parse(data);
            document.RootElement.WriteTo(writer);
        }
        else
        {
            writer.WriteStringValue(data);
        }
    }

    /// <summary>
    /// Reads the mod data, leaving out any that is null.
    /// </summary>
    /// <param name="reader">The JSON, at the start of the object.</param>
    /// <param name="typeToConvert">Not used.</param>
    /// <param name="options">Not used.</param>
    public override Dictionary<string, string> Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    )
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException("Mod entries must be a JSON object.");
        }

        var entries = new Dictionary<string, string>(StringComparer.Ordinal);
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            string id = reader.GetString();
            reader.Read();
            switch (reader.TokenType)
            {
                case JsonTokenType.String:
                    entries[id] = reader.GetString();
                    break;
                case JsonTokenType.Null:
                    break;
                default:
                    using (JsonDocument document = JsonDocument.ParseValue(ref reader))
                    {
                        entries[id] = document.RootElement.GetRawText();
                    }

                    break;
            }
        }

        return entries;
    }

    /// <summary>
    /// Writes the mod data as one JSON object with a property per mod.
    /// </summary>
    /// <param name="writer">The JSON writer to write to.</param>
    /// <param name="value">The data by mod ID.</param>
    /// <param name="options">Not used.</param>
    public override void Write(
        Utf8JsonWriter writer,
        Dictionary<string, string> value,
        JsonSerializerOptions options
    )
    {
        writer.WriteStartObject();
        foreach (KeyValuePair<string, string> entry in value)
        {
            writer.WritePropertyName(entry.Key);
            WriteData(
                writer,
                entry.Value
            );
        }

        writer.WriteEndObject();
    }
}
