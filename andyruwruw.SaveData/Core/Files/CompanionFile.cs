using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// The file next to a save that holds every mod's saved data for it.
///
/// It has one record for the newest save and one for the save before, because the older .sav is still on disk if the
/// game's own write fails.
/// </summary>
public sealed class CompanionFile
{
    /// <summary>
    /// The name of the file format, written into every companion file.
    /// </summary>
    public const string FormatName = "GGT-MODDATA";

    /// <summary>
    /// The only format version that is written and read.
    /// </summary>
    public const int CurrentFormatVersion = 3;

    /// <summary>
    /// The most records in one file: the newest save, and the one still on disk.
    /// </summary>
    public const int MaxRecords = 2;

    /// <summary>
    /// The deepest a companion file may be nested. With .NET's limit of 64, one deeply nested mod would make the whole
    /// file unreadable.
    /// </summary>
    internal const int MaxJsonDepth = 128;

    /// <summary>
    /// The JSON settings for reading any companion file and for writing compact ones.
    /// </summary>
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        MaxDepth = MaxJsonDepth,
    };

    /// <summary>
    /// The JSON settings for files with line breaks and indentation.
    /// </summary>
    private static readonly JsonSerializerOptions IndentedOptions = new()
    {
        WriteIndented = true,
        MaxDepth = MaxJsonDepth,
    };

    /// <summary>
    /// Builds the file for a new save: the new record, and the one for the save still on disk.
    /// </summary>
    /// <param name="newest">The record for the save that was just made.</param>
    /// <param name="existing">The companion file as it is now, or null when there is none.</param>
    /// <param name="onDiskHeaderHash">Header hash of the save on disk, or null when it could not be read.</param>
    public static CompanionFile Next(
        CompanionRecord newest,
        CompanionFile existing,
        string onDiskHeaderHash
    )
    {
        var next = new CompanionFile();
        next.Records.Add(newest);
        CompanionRecord previous = onDiskHeaderHash != null
            ? existing?.Find(onDiskHeaderHash)
            : existing?.Records.FirstOrDefault();
        if (previous != null && previous.HeaderHash != newest.HeaderHash)
        {
            next.Records.Add(previous);
        }

        return next;
    }

    /// <summary>
    /// Throws when this data would make a file that can't be written or read back.
    ///
    /// All mods share one file, so each mod's data is tried alone first.
    /// </summary>
    /// <param name="id">The data's ID: the mod ID, with a slash and the key when it has one.</param>
    /// <param name="entry">The data to try.</param>
    public static void CheckEntry(
        string id,
        StoredEntry entry
    )
    {
        var file = new CompanionFile();
        file.Records.Add(new CompanionRecord
        {
            HeaderHash = "check",
            Entries = { [id] = entry },
        });
        CompanionFile read = FromJsonBytes(file.ToJsonBytes());
        if (read == null || !read.Records[0].Entries.ContainsKey(id))
        {
            throw new InvalidOperationException("It can't be read back once stored.");
        }
    }

    /// <summary>
    /// Reads a companion file, or returns null when it is not valid or has another format version.
    /// </summary>
    /// <param name="json">The file's bytes, UTF-8, with or without the mark some editors put in front.</param>
    public static CompanionFile FromJsonBytes(ReadOnlySpan<byte> json)
    {
        if (json.StartsWith(Encoding.UTF8.Preamble))
        {
            json = json.Slice(Encoding.UTF8.Preamble.Length);
        }

        try
        {
            CompanionFile file = JsonSerializer.Deserialize<CompanionFile>(
                json,
                JsonOptions
            );
            if (file == null || file.Format != FormatName || file.FormatVersion != CurrentFormatVersion || file.Records == null)
            {
                return null;
            }

            file.Records = file.Records
                .Where(record => record != null && !string.IsNullOrEmpty(record.HeaderHash))
                .Take(MaxRecords)
                .ToList();
            foreach (CompanionRecord record in file.Records)
            {
                record.Entries ??= new Dictionary<string, StoredEntry>(StringComparer.Ordinal);
            }

            return file;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Marks the file as a companion file; always <see cref="FormatName"/> in a file that was read.
    /// </summary>
    public string Format { get; set; } = FormatName;

    /// <summary>
    /// The version of the file format, 0 when the file has none.
    /// </summary>
    public int FormatVersion { get; set; }

    /// <summary>
    /// The SaveData version that wrote the file.
    /// </summary>
    public string SaveDataVersion { get; set; }

    /// <summary>
    /// The stored records, newest first.
    /// </summary>
    public List<CompanionRecord> Records { get; set; } = new();

    /// <summary>
    /// Returns the record made for the save with this header, or null when there is none.
    /// </summary>
    /// <param name="headerHash">Hash of the save's JSON header; null or empty finds nothing.</param>
    public CompanionRecord Find(string headerHash)
    {
        return string.IsNullOrEmpty(headerHash) ? null : Records.FirstOrDefault(record => record.HeaderHash == headerHash);
    }

    /// <summary>
    /// Sets <see cref="FormatVersion"/> to the current version and returns the file as UTF-8 JSON.
    /// </summary>
    /// <param name="indented">True to write line breaks and indentation, for people who read the file.</param>
    public byte[] ToJsonBytes(bool indented = false)
    {
        FormatVersion = CurrentFormatVersion;
        return JsonSerializer.SerializeToUtf8Bytes(
            this,
            indented ? IndentedOptions : JsonOptions
        );
    }
}
