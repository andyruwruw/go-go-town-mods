using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// Mod data as older versions of this mod stored it: at the end of the .sav, and as a copy under BepInEx/config.
///
/// It is only read, so towns saved back then keep their data. New data goes into a <see cref="CompanionFile"/>.
/// </summary>
public sealed class ModDataBlock
{
    /// <summary>
    /// The only block version that is read.
    /// </summary>
    public const int CurrentVersion = 1;

    /// <summary>
    /// The JSON settings for reading any block and for writing compact ones.
    /// </summary>
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        MaxDepth = CompanionFile.MaxJsonDepth,
    };

    /// <summary>
    /// The JSON settings for writing a block with line breaks and indentation.
    /// </summary>
    private static readonly JsonSerializerOptions IndentedOptions = new()
    {
        WriteIndented = true,
        MaxDepth = CompanionFile.MaxJsonDepth,
    };

    /// <summary>
    /// Reads a block, or returns null when it is not valid JSON or has another version.
    /// </summary>
    /// <param name="json">The block's JSON, UTF-8.</param>
    public static ModDataBlock FromJsonBytes(ReadOnlySpan<byte> json)
    {
        try
        {
            ModDataBlock block = JsonSerializer.Deserialize<ModDataBlock>(
                json,
                JsonOptions
            );
            if (block is not { Version: CurrentVersion })
            {
                return null;
            }

            block.Entries ??= new Dictionary<string, string>(StringComparer.Ordinal);
            return block;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// The block's format version.
    /// </summary>
    public int Version { get; set; } = CurrentVersion;

    /// <summary>
    /// Hash of the JSON header of the save this block was made for.
    /// </summary>
    public string HeaderHash { get; set; }

    /// <summary>
    /// Hash of every byte the game wrote for that save, null or empty when only the header was known.
    /// </summary>
    public string GameDataHash { get; set; }

    /// <summary>
    /// Size in bytes of what the game wrote for that save.
    /// </summary>
    public int GameDataLength { get; set; }

    /// <summary>
    /// Each mod's data as text, by mod ID.
    /// </summary>
    [JsonConverter(typeof(EntriesJsonConverter))]
    public Dictionary<string, string> Entries { get; set; } = new(StringComparer.Ordinal);

    /// <summary>
    /// True when this block was made for the save with this fingerprint.
    /// </summary>
    /// <param name="save">Fingerprint of the save to compare with.</param>
    public bool BelongsTo(SaveFingerprint save)
    {
        if (Version != CurrentVersion || string.IsNullOrEmpty(HeaderHash) || HeaderHash != save.HeaderHash)
        {
            return false;
        }

        return string.IsNullOrEmpty(GameDataHash)
            || (GameDataHash == save.GameDataHash && GameDataLength == save.GameDataLength);
    }

    /// <summary>
    /// Returns the data in the form used today, without mod versions, which these older files did not note.
    /// </summary>
    public Dictionary<string, StoredEntry> ToStoredEntries()
    {
        return Entries.ToDictionary(
            entry => entry.Key,
            entry => new StoredEntry(
                entry.Value,
                null
            ),
            StringComparer.Ordinal
        );
    }

    /// <summary>
    /// Returns the data as a companion file with one record.
    /// </summary>
    public CompanionFile ToCompanionFile()
    {
        var file = new CompanionFile();
        file.Records.Add(new CompanionRecord
        {
            HeaderHash = HeaderHash,
            Entries = ToStoredEntries(),
        });
        return file;
    }

    /// <summary>
    /// Makes the block belong to one save by taking over its fingerprint.
    /// </summary>
    /// <param name="save">Fingerprint of that save.</param>
    public void BindTo(SaveFingerprint save)
    {
        HeaderHash = save.HeaderHash;
        GameDataHash = save.GameDataHash;
        GameDataLength = save.GameDataLength;
    }

    /// <summary>
    /// Returns the block as UTF-8 JSON.
    /// </summary>
    /// <param name="indented">True to write line breaks and indentation.</param>
    public byte[] ToJsonBytes(bool indented = false)
    {
        return JsonSerializer.SerializeToUtf8Bytes(
            this,
            indented ? IndentedOptions : JsonOptions
        );
    }
}
