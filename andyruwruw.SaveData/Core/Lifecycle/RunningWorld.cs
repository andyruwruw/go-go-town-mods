using System;
using System.Collections.Generic;

namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// The town being played, with every mod's saved data for it, also of mods that are not installed.
///
/// Each save starts from this data, and only the mod it belongs to replaces its part.
/// </summary>
internal sealed class RunningWorld
{
    /// <summary>
    /// Creates the world that starts now, before any mod hears about it.
    /// </summary>
    /// <param name="kind">Whether the town was loaded from a save, is new, or belongs to another player.</param>
    /// <param name="loaded">The mod data found for it.</param>
    public RunningWorld(
        WorldLoadKind kind,
        LoadedData loaded
    )
    {
        Kind = kind;
        Take(loaded);
    }

    /// <summary>
    /// How the town was started.
    /// </summary>
    public WorldLoadKind Kind { get; }

    /// <summary>
    /// False when the save's mod data could not be read, so nothing may be written over it.
    /// </summary>
    public bool IsKnown { get; private set; }

    /// <summary>
    /// The reason mods don't get their data for this town, in one sentence, or null when nothing went wrong.
    /// </summary>
    public string LoadProblem { get; private set; }

    /// <summary>
    /// True once this town's data was handed to all mods, even if their Loaded handlers still have to run.
    /// </summary>
    public bool Delivered { get; set; }

    /// <summary>
    /// The mod saved data the next save starts from, by ID.
    /// </summary>
    public Dictionary<string, StoredEntry> Stored { get; set; }

    /// <summary>
    /// The newest save of this world that has no leftover mod changes in it, or null.
    /// </summary>
    public SaveLocation LastCleanSave { get; set; }

    /// <summary>
    /// Path of a copy from before any mod left changes in a save of this town, or null.
    /// </summary>
    public string CleanCopy { get; set; }

    /// <summary>
    /// True once a save of this world had leftover mod changes.
    /// </summary>
    public bool HadLeftovers { get; set; }

    /// <summary>
    /// IDs of the saved data whose mod knows this town. Saves take these from the mods, and keep all others as they
    /// were.
    /// </summary>
    public HashSet<string> Loaded { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// Replaces this town's data with what was read for it.
    /// </summary>
    /// <param name="loaded">The mod data found for this world.</param>
    public void Take(LoadedData loaded)
    {
        IsKnown = loaded.IsKnown;
        LoadProblem = loaded.Problem;
        Stored = new Dictionary<string, StoredEntry>(
            loaded.Entries,
            StringComparer.Ordinal
        );
    }

    /// <summary>
    /// Returns the data stored under an ID, or null when there is none.
    /// </summary>
    /// <param name="id">The saved data's ID.</param>
    public string For(string id)
    {
        return Stored.TryGetValue(
            id,
            out StoredEntry entry
        ) ? entry.Data : null;
    }
}
