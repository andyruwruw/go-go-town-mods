using System;
using System.Collections.Generic;
using Core.Platform;
using Core.Saving;
using GoGoTownMods.SaveData.Core;

namespace GoGoTownMods.SaveData;

/// <summary>
/// Connects the game's saving and loading to <see cref="SaveLifecycle"/>, which stores and restores mod data.
///
/// The patches call it when the game saves, loads, or deletes a save. It reads the file name, town, and header from the
/// game and passes them on.
///
/// Mods only have to take their changes out during LoadSaveManager.SaveInternal, because the game collects all its data
/// there and writes the file later.
/// </summary>
internal sealed class SaveDataService
{
    /// <summary>
    /// The log for skipped saves and failed reads.
    /// </summary>
    private readonly ISaveDataLog _log;

    /// <summary>
    /// Values that could not be read from the game, so each is logged only once.
    /// </summary>
    private readonly HashSet<string> _failedReads = new(StringComparer.Ordinal);

    /// <summary>
    /// False when companion files would clash with the game's own save files, or null when not checked yet.
    /// </summary>
    private bool? _companionsUsable;

    /// <summary>
    /// Creates the service.
    /// </summary>
    /// <param name="log">The log for skipped saves and failed reads.</param>
    /// <param name="lifecycle">The save and load rules to pass the game's values to.</param>
    public SaveDataService(
        ISaveDataLog log,
        SaveLifecycle lifecycle
    )
    {
        _log = log;
        Lifecycle = lifecycle;
    }

    /// <summary>
    /// Works out which file belongs to a slot of the current town.
    /// </summary>
    /// <param name="manager">The game's save manager.</param>
    /// <param name="slot">The slot to look up.</param>
    private static SaveLocation Locate(
        LoadSaveManager manager,
        LoadSaveManager.SlotRef slot
    )
    {
        return Locate(
            manager,
            manager.GetFileName(slot)
        );
    }

    /// <summary>
    /// Works out the town and the full path for a save of the current town.
    /// </summary>
    /// <param name="manager">The game's save manager.</param>
    /// <param name="fileName">The save's file name.</param>
    private static SaveLocation Locate(
        LoadSaveManager manager,
        string fileName
    )
    {
        TownProfileInfo profile = GamePaths.ActiveProfile(manager);
        return new SaveLocation(
            fileName,
            GamePaths.TownName(profile),
            GamePaths.FullPath(
                fileName,
                profile
            )
        );
    }

    /// <summary>
    /// True when another save is still queued, because the game then skips the new one.
    /// </summary>
    /// <param name="manager">The game's save manager.</param>
    private static bool GameWillRefuseSave(LoadSaveManager manager)
    {
        LoadSaveManager.SaveCommitState state = manager.m_saveCommitState;
        return state == LoadSaveManager.SaveCommitState.Queued || state == LoadSaveManager.SaveCommitState.WritingQueued;
    }

    /// <summary>
    /// Reads the header of the save the game has just queued, or returns null when that is not this file.
    /// </summary>
    /// <param name="manager">The game's save manager.</param>
    /// <param name="fileName">The save the header has to belong to.</param>
    private static byte[] ReadQueuedMeta(
        LoadSaveManager manager,
        string fileName
    )
    {
        LoadSaveManager.PendingSaveCommit commit = manager.m_pendingSaveCommit;
        if (commit == null || commit.fileName != fileName || commit.meta == null)
        {
            return null;
        }

        return commit.meta;
    }

    /// <summary>
    /// The save and load rules, which don't know any game types.
    /// </summary>
    public SaveLifecycle Lifecycle { get; }

    /// <summary>
    /// Has mods take their changes out before the game serializes the world. Returns null when the game is about to
    /// refuse the save.
    /// </summary>
    /// <param name="manager">The game's save manager.</param>
    /// <param name="fileName">The file the game is about to save to.</param>
    public SaveSession BeginSave(
        LoadSaveManager manager,
        string fileName
    )
    {
        if (Read(
            "whether a save is already queued",
            () => GameWillRefuseSave(manager),
            false
        ))
        {
            _log.Info($"The game is skipping the save of {fileName} (another save is still queued); mods left untouched.");
            return null;
        }

        return Lifecycle.BeginSave(fileName);
    }

    /// <summary>
    /// Has mods put their changes back, then stores their data for the save the game has queued.
    /// </summary>
    /// <param name="manager">The game's save manager.</param>
    /// <param name="session">The save <see cref="BeginSave"/> started, or null to do nothing.</param>
    /// <param name="serialized">False when the game's method threw; the mod data is then not stored.</param>
    public void EndSave(
        LoadSaveManager manager,
        SaveSession session,
        bool serialized
    )
    {
        if (session == null)
        {
            return;
        }

        Lifecycle.PutBack(session);
        if (!serialized)
        {
            _log.Warning($"Save of {session.FileName} threw; mod data not stored.");
            return;
        }

        Lifecycle.Store(
            session,
            Read(
                "where saves are kept",
                () => Locate(
                    manager,
                    session.FileName
                ),
                null
            ),
            Read(
                "the queued save's header",
                () => ReadQueuedMeta(
                    manager,
                    session.FileName
                ),
                null
            ),
            Read(
                "the save file extension",
                () => CompanionsUsable(manager),
                true
            )
        );
    }

    /// <summary>
    /// Reads the mod data of the save the game is about to load.
    /// </summary>
    /// <param name="slot">The slot the game is about to load.</param>
    public void BeginLoad(LoadSaveManager.SlotRef slot)
    {
        Lifecycle.BeginLoad(Read(
            "which save is being loaded",
            () => Locate(
                LoadSaveManager.Instance,
                slot
            ),
            null
        ));
    }

    /// <summary>
    /// Deletes the mod data of a save the game has just deleted.
    /// </summary>
    /// <param name="manager">The game's save manager.</param>
    /// <param name="slot">The deleted slot.</param>
    public void OnSlotDeleted(
        LoadSaveManager manager,
        LoadSaveManager.SlotRef slot
    )
    {
        if (slot.Index >= 0)
        {
            Lifecycle.SaveDeleted(Locate(
                manager,
                slot
            ));
        }
    }

    /// <summary>
    /// Gives mods their data once the game has finished loading, and retries failed writes, every frame.
    /// </summary>
    /// <param name="manager">The game's save manager; null while the game has none yet.</param>
    public void Tick(LoadSaveManager manager)
    {
        Lifecycle.Tick(
            manager != null && !manager.m_loading,
            Environment.TickCount64
        );
    }

    /// <summary>
    /// False when the game's save files have an extension that clashes with companion files.
    /// </summary>
    /// <param name="manager">The game's save manager.</param>
    private bool CompanionsUsable(LoadSaveManager manager)
    {
        if (!_companionsUsable.HasValue)
        {
            string extension = manager.Extension;
            _companionsUsable = !CompanionStore.ConflictsWithSaveExtension(extension);
            if (!_companionsUsable.Value)
            {
                _log.Error($"The game saves as '{extension}', which clashes with companion files; mod data is kept under BepInEx/config only.");
            }
        }

        return _companionsUsable.Value;
    }

    /// <summary>
    /// Reads something from the game, or returns the fallback and logs the failure once.
    ///
    /// Takes a delegate, because a member removed by a game update throws when the method using it is first called.
    /// </summary>
    /// <param name="what">The name of the value that is read, for the log.</param>
    /// <param name="read">Reads the value from the game.</param>
    /// <param name="fallback">The value to use when reading fails.</param>
    private T Read<T>(
        string what,
        Func<T> read,
        T fallback
    )
    {
        try
        {
            return read();
        }
        catch (Exception ex)
        {
            if (_failedReads.Add(what))
            {
                _log.Error($"Could not read {what} from the game: {ex.Message}");
            }

            return fallback;
        }
    }
}
