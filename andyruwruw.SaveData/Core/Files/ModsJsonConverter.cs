using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// Reads and writes the mod data inside a companion file, one block per mod:
/// {"ModId":..,"ModVersion":..,"Data":{"&lt;key&gt;":..}}.
///
/// A mod's main data has the key "". A mod has two blocks when its data comes from two versions of it.
/// </summary>
public sealed class ModsJsonConverter : JsonConverter<Dictionary<string, StoredEntry>>
{
    /// <summary>
    /// Property with the ID of the mod that owns the block's data.
    /// </summary>
    private const string ModId = "ModId";

    /// <summary>
    /// Property with the version of the mod that wrote the data.
    /// </summary>
    private const string ModVersion = "ModVersion";

    /// <summary>
    /// Property with the mod's saved data by key.
    /// </summary>
    private const string Data = "Data";

    /// <summary>
    /// Reads the blocks of all mods back into one dictionary by ID.
    /// </summary>
    /// <param name="reader">The JSON, at the start of the array of blocks.</param>
    /// <param name="typeToConvert">Not used.</param>
    /// <param name="options">Not used.</param>
    public override Dictionary<string, StoredEntry> Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    )
    {
        using JsonDocument document = JsonDocument.ParseValue(ref reader);
        var entries = new Dictionary<string, StoredEntry>(StringComparer.Ordinal);
        foreach (JsonElement mod in document.RootElement.EnumerateArray())
        {
            string modId = mod.GetProperty(ModId).GetString();
            string version = mod.GetProperty(ModVersion).GetString();
            foreach (JsonProperty entry in mod.GetProperty(Data).EnumerateObject())
            {
                string data = entry.Value.ValueKind == JsonValueKind.String ? entry.Value.GetString() : entry.Value.GetRawText();
                entries[EntryRegistry.IdFor(
                    modId,
                    entry.Name
                )] = new StoredEntry(
                    data,
                    version
                );
            }
        }

        return entries;
    }

    /// <summary>
    /// Writes a JSON array with one block for each mod and mod version.
    /// </summary>
    /// <param name="writer">The JSON writer to write to.</param>
    /// <param name="value">The mod saved data by ID.</param>
    /// <param name="options">Not used.</param>
    public override void Write(
        Utf8JsonWriter writer,
        Dictionary<string, StoredEntry> value,
        JsonSerializerOptions options
    )
    {
        writer.WriteStartArray();
        foreach (var mod in value.GroupBy(entry => (Id: EntryRegistry.OwnerOf(entry.Key), entry.Value.ModVersion)))
        {
            writer.WriteStartObject();
            writer.WriteString(
                ModId,
                mod.Key.Id
            );
            writer.WriteString(
                ModVersion,
                mod.Key.ModVersion
            );
            writer.WriteStartObject(Data);
            foreach (KeyValuePair<string, StoredEntry> entry in mod)
            {
                writer.WritePropertyName(EntryRegistry.KeyOf(entry.Key));
                EntriesJsonConverter.WriteData(
                    writer,
                    entry.Value.Data
                );
            }

            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }
}
