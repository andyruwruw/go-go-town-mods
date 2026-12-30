using System;
using System.Collections.Generic;

namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// Finds and holds the mod data that belongs to a save being loaded.
///
/// It looks in the companion file, then in the block an older version added to the .sav, then in the copy under
/// BepInEx/config, and only takes data made for exactly this save.
/// </summary>
public sealed class LoadedData
{
    /// <summary>
    /// Source shown in the log for data from the companion file next to the save.
    /// </summary>
    public const string FromCompanion = "companion file";

    /// <summary>
    /// Source shown in the log for data an older version appended to the save itself.
    /// </summary>
    public const string FromSaveFile = "block in save file";

    /// <summary>
    /// Source shown in the log for data from the copy under BepInEx/config.
    /// </summary>
    public const string FromConfigFolder = "BepInEx/config";

    /// <summary>
    /// Pairs the data with where it came from.
    /// </summary>
    /// <param name="entries">The mod saved data by ID.</param>
    /// <param name="source">The place the data was found in, as shown in the log.</param>
    /// <param name="problem">The reason data is missing, in one sentence for mods, or null.</param>
    private LoadedData(
        IReadOnlyDictionary<string, StoredEntry> entries,
        string source,
        string problem = null
    )
    {
        Entries = entries;
        Source = source;
        Problem = problem;
    }

    /// <summary>
    /// The save was read and has no mod data.
    /// </summary>
    public static LoadedData None { get; } = new(
        new Dictionary<string, StoredEntry>(),
        "none"
    );

    /// <summary>
    /// The save could not be read, so it may have mod data nobody has seen.
    /// </summary>
    public static LoadedData Unknown { get; } = new(
        new Dictionary<string, StoredEntry>(),
        "unknown",
        "The town's mod data could not be read, so nothing is stored for this town until it is loaded again."
    );

    /// <summary>
    /// The save's file with mod data is damaged. A copy of it is kept, and the town goes on without its data.
    /// </summary>
    public static LoadedData Damaged { get; } = new(
        new Dictionary<string, StoredEntry>(),
        "damaged file",
        "The file with the town's mod data is damaged. A copy of it is kept."
    );

    /// <summary>
    /// Finds the mod data made for this save. Returns <see cref="Unknown"/> when the save can't be read, and
    /// <see cref="None"/> when nothing matches.
    /// </summary>
    /// <param name="file">All bytes of the save, or null when it is missing.</param>
    /// <param name="companion">Contents of the save's companion file, or null when there are none.</param>
    /// <param name="configCopy">Contents of the copy under BepInEx/config, or null when there are none.</param>
    public static LoadedData Resolve(
        byte[] file,
        CompanionFile companion,
        CompanionFile configCopy
    )
    {
        if (file == null
            || !SaveFileLayout.TryParseHeader(
                file,
                out _,
                out int metaOffset,
                out int metaLength
            )
            || (long)metaOffset + metaLength > file.Length)
        {
            return Unknown;
        }

        string headerHash = SaveFingerprint.Hash(file.AsSpan(
            metaOffset,
            metaLength
        ));
        CompanionRecord record = companion?.Find(headerHash);
        if (record != null)
        {
            return new LoadedData(
                record.Entries,
                FromCompanion
            );
        }

        if (SaveFileLayout.TryParse(
            file,
            out SaveFileLayout layout
        ) && ModDataTrailer.TryRead(
            file,
            layout,
            out ModDataBlock inFile
        ))
        {
            return new LoadedData(
                inFile.ToStoredEntries(),
                FromSaveFile
            );
        }

        record = configCopy?.Find(headerHash);
        return record == null ? None : new LoadedData(
            record.Entries,
            FromConfigFolder
        );
    }

    /// <summary>
    /// The mod saved data that was found, by ID.
    /// </summary>
    public IReadOnlyDictionary<string, StoredEntry> Entries { get; }

    /// <summary>
    /// The place the data was found in, as shown in the log.
    /// </summary>
    public string Source { get; }

    /// <summary>
    /// The reason data is missing, in one sentence for mods, or null when nothing went wrong.
    /// </summary>
    public string Problem { get; }

    /// <summary>
    /// True when the save has mod data, or had some that can't be read.
    /// </summary>
    public bool MayHaveData => Count > 0 || Problem != null;

    /// <summary>
    /// True when the save could be read, even if it has no mod data.
    /// </summary>
    public bool IsKnown => this != Unknown;

    /// <summary>
    /// Number of pieces of mod saved data found.
    /// </summary>
    public int Count => Entries.Count;

    /// <summary>
    /// Returns the data stored under an ID, or null when there is none.
    /// </summary>
    /// <param name="modId">The ID to look up.</param>
    public string For(string modId)
    {
        return modId != null && Entries.TryGetValue(
            modId,
            out StoredEntry entry
        ) ? entry.Data : null;
    }
}
