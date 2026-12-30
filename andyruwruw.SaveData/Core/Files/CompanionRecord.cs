using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// Every mod's saved data for one save, by ID.
///
/// <see cref="HeaderHash"/> ties it to exactly one save. <see cref="SaveFile"/> and <see cref="DateTicks"/> are only
/// for people who read the file or the log.
/// </summary>
public sealed class CompanionRecord
{
    /// <summary>
    /// Creates the record for one save from the header the game queued for it.
    /// </summary>
    /// <param name="meta">The save's JSON header, byte for byte as the game writes it.</param>
    /// <param name="saveFile">The save's file name.</param>
    /// <param name="entries">The mod saved data to store, by ID.</param>
    public static CompanionRecord Create(
        ReadOnlySpan<byte> meta,
        string saveFile,
        IReadOnlyDictionary<string, StoredEntry> entries
    )
    {
        return new CompanionRecord
        {
            HeaderHash = SaveFingerprint.Hash(meta),
            SaveFile = saveFile,
            DateTicks = ReadDate(meta),
            Entries = new Dictionary<string, StoredEntry>(
                entries,
                StringComparer.Ordinal
            ),
        };
    }

    /// <summary>
    /// Returns the date in a save's header in ticks of 100 ns, or 0 when it has none.
    /// </summary>
    /// <param name="meta">The save's JSON header.</param>
    private static long ReadDate(ReadOnlySpan<byte> meta)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(meta.ToArray());
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty(
                    "Date",
                    out JsonElement date
                )
                && date.ValueKind == JsonValueKind.Number
                && date.TryGetInt64(out long ticks)
                ? ticks
                : 0;
        }
        catch (JsonException)
        {
            return 0;
        }
    }

    /// <summary>
    /// Hash of the JSON header of the save this record was made for.
    /// </summary>
    public string HeaderHash { get; set; }

    /// <summary>
    /// File name of the save this record was made for, never used to find a record.
    /// </summary>
    public string SaveFile { get; set; }

    /// <summary>
    /// The date in the save's header, in ticks of 100 ns, never used to find a record.
    /// </summary>
    public long DateTicks { get; set; }

    /// <summary>
    /// The mod saved data by ID, named "Mods" and grouped by mod in the file.
    /// </summary>
    [JsonPropertyName("Mods")]
    [JsonConverter(typeof(ModsJsonConverter))]
    public Dictionary<string, StoredEntry> Entries { get; set; } = new(StringComparer.Ordinal);
}
