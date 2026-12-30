using System;
using System.Collections.Generic;

namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// One save in progress: which mods took their changes out of the game, and the data to store.
///
/// <see cref="SaveLifecycle"/> creates it before the game saves and finishes it afterwards.
/// </summary>
internal sealed class SaveSession
{
    /// <summary>
    /// Starts a save with a copy of the data the world already has.
    /// </summary>
    /// <param name="fileName">Name of the save the game is about to write.</param>
    /// <param name="world">The world being saved, or null when none finished loading.</param>
    public SaveSession(
        string fileName,
        RunningWorld world
    )
    {
        FileName = fileName;
        World = world;
        Entries = world == null
            ? new Dictionary<string, StoredEntry>(StringComparer.Ordinal)
            : new Dictionary<string, StoredEntry>(
                world.Stored,
                StringComparer.Ordinal
            );
    }

    /// <summary>
    /// Name of the save the game is writing.
    /// </summary>
    public string FileName { get; }

    /// <summary>
    /// The world being saved, or null when none finished loading; nothing is stored then.
    /// </summary>
    public RunningWorld World { get; }

    /// <summary>
    /// The mod saved data that is part of this save, in the order its changes were taken out.
    /// </summary>
    public List<IOpenEntry> Collected { get; } = new();

    /// <summary>
    /// The data to store: everything the town already had, with newer data from mods on top.
    /// </summary>
    public Dictionary<string, StoredEntry> Entries { get; }

    /// <summary>
    /// The mods whose changes could not be taken out, by ID, with what stayed in the game.
    /// </summary>
    public List<string> NotClean { get; } = new();

    /// <summary>
    /// Path of a copy of the town from before mods left changes in it, or null.
    /// </summary>
    public string CleanCopy { get; set; }
}
