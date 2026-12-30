using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using GoGoTownMods.SaveData.Core.Props;
using GoGoTownMods.SaveData.Core.Serialization;

namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// Stores every mod's data when the game saves, and gives it back when a save loads. SaveDataService calls it from the
/// game's hooks.
///
/// Save: <see cref="BeginSave"/> (mods take their changes out), the game collects its data, <see cref="PutBack"/> (mods
/// put their changes back), <see cref="Store"/> (the companion file is written).
///
/// Load: <see cref="BeginLoad"/> (the mod data is read), the game loads the town, <see cref="EndLoad"/>, then
/// <see cref="Tick"/> gives mods their data.
///
/// Only a mod itself replaces its stored data. Data of a mod that is missing or failed to load it is kept, and an error
/// in one mod never affects another.
/// </summary>
internal sealed class SaveLifecycle : IEntryHost
{
    /// <summary>
    /// Time between tries to write companion files that failed, in milliseconds.
    /// </summary>
    private const int RetryMilliseconds = 1000;

    /// <summary>
    /// Raised when the running town is about to go away because another one loads.
    /// </summary>
    public event Action WorldChanging;

    /// <summary>
    /// The player's settings, read when needed.
    /// </summary>
    private readonly SaveDataSettings _settings;

    /// <summary>
    /// SaveData's own version, written into every file.
    /// </summary>
    private readonly string _version;

    /// <summary>
    /// Returns the version of an installed mod by its plugin GUID, or null when it is not there.
    /// </summary>
    private readonly Func<string, string> _versionOfMod;

    /// <summary>
    /// Holds mod data under BepInEx/config when a companion file can't be written.
    /// </summary>
    private readonly BackupStore _configStore;

    /// <summary>
    /// Keeps copies of data that could not be read, and of files about to lose their save.
    /// </summary>
    private readonly UnreadableDataStore _unreadable;

    /// <summary>
    /// Keeps copies of whole saves.
    /// </summary>
    private readonly SaveArchive _archive;

    /// <summary>
    /// IDs the player was already warned about for their size.
    /// </summary>
    private readonly HashSet<string> _sizeWarned = new(StringComparer.Ordinal);

    /// <summary>
    /// The saved data mods have open, in the order they opened it.
    /// </summary>
    private readonly List<IOpenEntry> _entries = new();

    /// <summary>
    /// IDs of saved data a mod closed this session, which saves of every town drop.
    /// </summary>
    private readonly HashSet<string> _closed = new(StringComparer.Ordinal);

    /// <summary>
    /// Damaged files that were already copied away this session, by <see cref="DamageKey"/>.
    /// </summary>
    private readonly HashSet<string> _damagedKept = new(StringComparer.Ordinal);

    /// <summary>
    /// Writes that failed and are tried again, by companion path.
    /// </summary>
    private readonly Dictionary<string, CompanionWrite> _retries = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Labels of saves whose old mod data was already copied away this session.
    /// </summary>
    private readonly HashSet<string> _orphansKept = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The world being played, or null when none finished loading.
    /// </summary>
    private RunningWorld _world;

    /// <summary>
    /// Mod data of the save being loaded, held from <see cref="BeginLoad"/> to <see cref="EndLoad"/>; otherwise null.
    /// </summary>
    private LoadedData _loading;

    /// <summary>
    /// The loaded save whose companion file was locked, to be read again when the town is ready.
    /// </summary>
    private SaveLocation _lockedLoad;

    /// <summary>
    /// The reason nothing is stored this session, or null while storing works.
    /// </summary>
    private string _storageOffReason;

    /// <summary>
    /// Name of the loaded save or kind of world, used in the names of unreadable files.
    /// </summary>
    private string _currentSaveLabel;

    /// <summary>
    /// Path of the backup made when the last load began, or null when none was made.
    /// </summary>
    private string _loadCopy;

    /// <summary>
    /// Earliest time for the next retry, on the clock passed to <see cref="Tick"/>.
    /// </summary>
    private long _nextRetry;

    /// <summary>
    /// Creates the lifecycle with no world and no open saved data.
    /// </summary>
    /// <param name="log">The log for everything the player or a mod author should know.</param>
    /// <param name="settings">The player's settings; later changes to this object take effect.</param>
    /// <param name="version">SaveData's own version.</param>
    /// <param name="versionOfMod">
    /// Returns the version of an installed mod by its plugin GUID, or null when it is not there.
    /// </param>
    /// <param name="configStore">Stores mod data while a companion file can't be written.</param>
    /// <param name="unreadable">Keeps mod data that could not be read.</param>
    /// <param name="archive">Keeps copies of whole saves.</param>
    public SaveLifecycle(
        ISaveDataLog log,
        SaveDataSettings settings,
        string version,
        Func<string, string> versionOfMod,
        BackupStore configStore,
        UnreadableDataStore unreadable,
        SaveArchive archive
    )
    {
        Log = log;
        _settings = settings;
        _version = version;
        _versionOfMod = versionOfMod;
        _configStore = configStore;
        _unreadable = unreadable;
        _archive = archive;
        Serializer = new SaveDataSerializer();
    }

    /// <summary>
    /// Returns the reason a town's mod data can't be stored, as the end of a log sentence, or null when it can.
    /// </summary>
    /// <param name="world">The world to check; null when none is running.</param>
    private static string WhyNotStorable(RunningWorld world)
    {
        if (world == null)
        {
            return "no town finished loading.";
        }

        if (world.Kind == WorldLoadKind.MultiplayerJoin)
        {
            return "this is another player's town, and only its host keeps its mod data.";
        }

        return world.IsKnown ? null : "this town's mod data could not be read when it loaded, so it is left as it was. Load the save again to retry.";
    }

    /// <summary>
    /// Names a save by its town and file name, for the names of kept files.
    /// </summary>
    /// <param name="location">The save to name.</param>
    private static string LabelFor(SaveLocation location)
    {
        return $"{location.Town}_{Path.GetFileNameWithoutExtension(location.FileName)}";
    }

    /// <summary>
    /// Identifies a damaged file by its path and contents.
    /// </summary>
    /// <param name="file">The damaged file.</param>
    private static string DamageKey(StoredFile<CompanionFile> file)
    {
        return $"{file.Path}:{SaveFingerprint.Hash(file.Damaged)}";
    }

    /// <summary>
    /// Tells every mod with data in a save that it was not written.
    /// </summary>
    /// <param name="session">The save.</param>
    /// <param name="reason">The reason, in one sentence.</param>
    private static void ReportNotWritten(
        SaveSession session,
        string reason
    )
    {
        var error = new SaveDataError(
            SaveDataProblem.FileNotWritten,
            reason
        );
        foreach (IOpenEntry entry in session.Collected.Where(entry => session.Entries.ContainsKey(entry.Id)))
        {
            entry.ReportNotWritten(error);
        }
    }

    /// <summary>
    /// The log for SaveData's messages.
    /// </summary>
    public ISaveDataLog Log { get; }

    /// <summary>
    /// Turns the typed saved data of mods into JSON and back.
    /// </summary>
    public SaveDataSerializer Serializer { get; }

    /// <summary>
    /// False when the save hook is missing, so mods can't take anything out of the game's saves.
    /// </summary>
    public bool CanHoldOut { get; set; } = true;

    /// <summary>
    /// Creates what mods added to a town when it is loaded, or null when nothing does.
    /// </summary>
    public ITownFiller Filler { get; set; }

    /// <summary>
    /// Stops all storing for this session, leaving existing files as they are.
    /// </summary>
    /// <param name="reason">The reason, as a sentence for the log; it is shown at every save.</param>
    public void TurnStorageOff(string reason)
    {
        _storageOffReason = reason;
    }

    /// <summary>
    /// True while saves of the running town store mod data.
    /// </summary>
    public bool IsStoring => CanHoldOut && _storageOffReason == null && WhyNotStorable(_world) == null;

    /// <summary>
    /// Keeps a copy of saved data a mod could not read, and returns its path or null. Never throws.
    /// </summary>
    /// <param name="entryId">The saved data's ID.</param>
    /// <param name="data">The stored data, unchanged.</param>
    public string KeepUnreadable(
        string entryId,
        string data
    )
    {
        try
        {
            return _unreadable.Keep(
                entryId,
                _currentSaveLabel,
                data,
                DateTime.Now
            );
        }
        catch (Exception ex)
        {
            Log.Warning($"Could not keep a copy of {entryId}'s unreadable data: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Has newly opened saved data take part in saves and loads, and gives it the running town's data right away.
    /// </summary>
    /// <param name="entry">The mod saved data.</param>
    public void Register(IOpenEntry entry)
    {
        _entries.Add(entry);
        Log.Info($"Saved data opened: {entry.Id}");
        if (_versionOfMod(EntryRegistry.OwnerOf(entry.Id)) == null)
        {
            Log.Warning($"{entry.Id} is not the GUID of a loaded plugin, so its data is stored without a mod version. Mods should use their plugin GUID.");
        }

        _closed.Remove(entry.Id);
        RunningWorld world = _world;
        if (world is { Delivered: true } && TryTakeIn(
            entry,
            world
        ))
        {
            RaiseLoaded(
                entry,
                world
            );
        }
    }

    /// <summary>
    /// Leaves saved data out of later saves, because it is being closed.
    /// </summary>
    /// <param name="entry">The mod saved data.</param>
    public void Unregister(IOpenEntry entry)
    {
        if (_entries.Remove(entry))
        {
            _closed.Add(entry.Id);
            _world?.Loaded.Remove(entry.Id);
        }
    }

    /// <summary>
    /// Starts a save, where every mod takes its changes out of the game. Never throws, so the game's save always goes
    /// on.
    /// </summary>
    /// <param name="fileName">Name of the save the game is about to write.</param>
    public SaveSession BeginSave(string fileName)
    {
        var session = new SaveSession(
            fileName,
            _world
        );
        var asked = new HashSet<IOpenEntry>();
        IOpenEntry entry;

        // Handlers may open or close entries, which changes the list while it is walked.
        while ((entry = NextToAsk(asked)) != null)
        {
            asked.Add(entry);
            Collect(
                entry,
                session
            );
        }

        foreach (string closed in _closed)
        {
            session.Entries.Remove(closed);
        }

        if (session.NotClean.Count > 0)
        {
            // Now, because the game may start overwriting that file as soon as this save is queued.
            session.CleanCopy = CopyFromBefore(session.World);
        }

        return session;
    }

    /// <summary>
    /// Has every mod put its changes back into the game, in reverse order.
    /// </summary>
    /// <param name="session">The save that <see cref="BeginSave"/> started.</param>
    public void PutBack(SaveSession session)
    {
        for (int i = session.Collected.Count - 1; i >= 0; i--)
        {
            session.Collected[i].HoldOut.End();
            TryEndSave(session.Collected[i]);
        }
    }

    /// <summary>
    /// Writes the mod data for the save the game has queued, tied to it by its JSON <paramref name="header"/>.
    /// </summary>
    /// <param name="session">The save that <see cref="BeginSave"/> started, after <see cref="PutBack"/>.</param>
    /// <param name="location">The save the game is writing, or null when it is not known.</param>
    /// <param name="header">
    /// The queued save's JSON header, or null when it could not be read; nothing is written then.
    /// </param>
    /// <param name="companionsUsable">
    /// False when companion files would clash with the game's own saves; the data then goes under BepInEx/config.
    /// </param>
    public void Store(
        SaveSession session,
        SaveLocation location,
        byte[] header,
        bool companionsUsable
    )
    {
        if (session.NotClean.Count > 0)
        {
            Log.Warning($"{session.FileName} may contain changes from {string.Join(", ", session.NotClean)} that could not be taken out (see the errors above). Keep those mods installed while you use this save."
                + (session.CleanCopy == null ? string.Empty : $" A copy from before is at {session.CleanCopy}."));
        }
        else if (session.World != null)
        {
            session.World.LastCleanSave = location;
        }

        string notStored = _storageOffReason ?? WhyNotStorable(session.World);
        if (notStored != null)
        {
            Log.Warning($"Mod data is not stored with {session.FileName}: {notStored}");
            KeepOrphan(location);
            if (session.World != null && session.World.Kind != WorldLoadKind.MultiplayerJoin)
            {
                ReportNotWritten(
                    session,
                    notStored
                );
            }

            return;
        }

        // Closed since the save began, in a Saved handler for example.
        foreach (string closed in _closed)
        {
            session.Entries.Remove(closed);
        }

        session.World.Stored = session.Entries;
        if (location == null || header == null || header.Length == 0)
        {
            if (session.Entries.Count > 0)
            {
                Log.Warning($"Could not read where {session.FileName} goes or its queued header; mod data not stored in this save.");
                ReportNotWritten(
                    session,
                    "SaveData could not read where the game saves to."
                );
            }

            return;
        }

        CompanionRecord record = CompanionRecord.Create(
            header,
            session.FileName,
            session.Entries
        );
        bool stored = location.CompanionPath != null && companionsUsable
            ? StoreInCompanion(
                location,
                record
            )
            : StoreInConfig(
                location,
                record
            );
        if (!stored)
        {
            ReportNotWritten(
                session,
                $"The mod data for {session.FileName} could not be written to disk."
            );
        }
    }

    /// <summary>
    /// Reads the mod data of a save the game is about to load.
    /// </summary>
    /// <param name="location">The save about to be loaded.</param>
    public void BeginLoad(SaveLocation location)
    {
        AnnounceNewWorld();
        _world = null;
        _lockedLoad = null;
        _loadCopy = null;
        _loading = LoadedData.Unknown;
        if (location == null)
        {
            Log.Error("Could not tell which save is being loaded; mods start without data and nothing is stored for this town.");
            return;
        }

        _currentSaveLabel = LabelFor(location);
        _loading = ReadModData(
            location,
            false
        );
        _loadCopy = BackUp(
            location,
            _loading.MayHaveData
        );
    }

    /// <summary>
    /// Finishes a load, so mods get the data <see cref="BeginLoad"/> read once the town is ready.
    /// </summary>
    /// <param name="succeeded">False when the game's load threw, so no town is running.</param>
    public void EndLoad(bool succeeded)
    {
        LoadedData loaded = _loading ?? LoadedData.Unknown;
        _loading = null;
        if (succeeded)
        {
            _world = new RunningWorld(
                WorldLoadKind.SaveFile,
                loaded
            )
            {
                CleanCopy = _loadCopy,
            };
            return;
        }

        _world = null;
        Log.Error("The game failed to load this save. No mod data is stored until a town loads.");
    }

    /// <summary>
    /// Starts a world that has no mod data yet: a new game, or another player's town.
    /// </summary>
    /// <param name="kind">Whether the town was loaded from a save, is new, or belongs to another player.</param>
    public void StartWithoutSave(WorldLoadKind kind)
    {
        AnnounceNewWorld();
        _currentSaveLabel = kind.ToString();
        _lockedLoad = null;
        _world = new RunningWorld(
            kind,
            LoadedData.None
        );
    }

    /// <summary>
    /// Deletes the mod data of a save the player has deleted, if its .sav is really gone.
    /// </summary>
    /// <param name="location">The deleted save; null does nothing.</param>
    public void SaveDeleted(SaveLocation location)
    {
        if (location?.SavePath == null || File.Exists(location.SavePath))
        {
            return;
        }

        _retries.Remove(location.CompanionPath);
        TryDeleteCompanion(location.CompanionPath);
        TryDeleteConfigCopy(
            location.Town,
            location.FileName
        );
    }

    /// <summary>
    /// Gives mods a new town's data once the game is ready, and retries failed writes, every frame.
    /// </summary>
    /// <param name="worldReady">True when the game is done loading.</param>
    /// <param name="now">Current time on that clock; it only paces the retries.</param>
    public void Tick(
        bool worldReady,
        long now
    )
    {
        if (worldReady && _world is { Delivered: false })
        {
            RunningWorld world = _world;
            if (_lockedLoad != null)
            {
                world.Take(ReadModData(
                    _lockedLoad,
                    true
                ));
                _lockedLoad = null;
            }

            Deliver(world);
            ReportMissingMods(world);
        }

        if (_retries.Count > 0 && now >= _nextRetry)
        {
            _nextRetry = now + RetryMilliseconds;
            RetryWrites();
        }
    }

    /// <summary>
    /// Finds the entry whose turn it is in a save, or returns null when all had theirs. Placed props are last to leave
    /// the town and first to be back, so the handlers of all mods find them in it.
    /// </summary>
    /// <param name="asked">The entries that had their turn.</param>
    private IOpenEntry NextToAsk(HashSet<IOpenEntry> asked)
    {
        List<IOpenEntry> left = _entries.FindAll(entry => !asked.Contains(entry));
        return left.Find(entry => entry.ValueType != typeof(ActorsData)) ?? left.FirstOrDefault();
    }

    /// <summary>
    /// Copies the last clean save the first time a mod leaves changes in one, and returns the copy's path or null.
    /// </summary>
    /// <param name="world">The world being saved; null gives null.</param>
    private string CopyFromBefore(RunningWorld world)
    {
        if (world == null)
        {
            return null;
        }

        if (!world.HadLeftovers)
        {
            world.HadLeftovers = true;
            world.CleanCopy = BackUp(
                world.LastCleanSave,
                world.Stored.Count > 0
            ) ?? world.CleanCopy;
        }

        return world.CleanCopy;
    }

    /// <summary>
    /// Copies a whole save to the archive, and returns the copy's path or null when it was not copied.
    /// </summary>
    /// <param name="location">The save to copy; null copies nothing.</param>
    /// <param name="hasModData">True when the save has, or may have, mod data.</param>
    private string BackUp(
        SaveLocation location,
        bool hasModData
    )
    {
        if (location?.SavePath == null || _settings.SaveBackups <= 0)
        {
            return null;
        }

        try
        {
            string copy = _archive.Keep(
                location,
                _configStore.PathFor(
                    location.Town,
                    location.FileName
                ),
                hasModData,
                _settings.SaveBackups,
                DateTime.Now
            );
            if (copy == null)
            {
                Log.Warning($"Did not back up {location.FileName}: it is missing or not a complete save.");
            }
            else
            {
                Log.Info($"Backed up {location.FileName} to {copy}.");
            }

            return copy;
        }
        catch (Exception ex)
        {
            Log.Warning($"Could not back up {location.FileName}: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Raises <see cref="WorldChanging"/>, logging errors from handlers, and has all saved data forget the last town.
    /// </summary>
    private void AnnounceNewWorld()
    {
        try
        {
            WorldChanging?.Invoke();
        }
        catch (Exception ex)
        {
            LogFailure(
                "Letting go of the last town failed",
                ex
            );
        }

        foreach (IOpenEntry entry in _entries)
        {
            entry.LeaveWorld();
        }
    }

    /// <summary>
    /// Finds the mod data of a save on disk, or <see cref="LoadedData.Unknown"/> when some may exist that could not be
    /// read.
    /// </summary>
    /// <param name="location">The save being loaded.</param>
    /// <param name="lastTry">
    /// False during the load, when a locked file is tried again later; true on that second try.
    /// </param>
    private LoadedData ReadModData(
        SaveLocation location,
        bool lastTry
    )
    {
        try
        {
            byte[] file = location.SavePath != null && File.Exists(location.SavePath) ? SaveFileStore.ReadShared(location.SavePath) : null;
            StoredFile<CompanionFile> companion = CompanionStore.Inspect(location.CompanionPath);
            StoredFile<CompanionFile> copy = _configStore.Inspect(
                location.Town,
                location.FileName
            );
            LoadedData loaded = LoadedData.Resolve(
                file,
                companion.Contents,
                copy.Contents
            );
            if (loaded == LoadedData.None)
            {
                if (companion.IsLocked || copy.IsLocked)
                {
                    ReportLocked(
                        location,
                        Path.GetFileName(companion.IsLocked ? companion.Path : copy.Path),
                        lastTry
                    );
                    return LoadedData.Unknown;
                }

                bool companionSafe = SetAsideIfDamaged(companion);
                bool copySafe = SetAsideIfDamaged(copy);
                if (!companionSafe || !copySafe)
                {
                    return LoadedData.Unknown;
                }

                if (companion.Damaged != null || copy.Damaged != null)
                {
                    return LoadedData.Damaged;
                }
            }

            LogLoading(
                location,
                loaded,
                companion.Contents
            );
            return loaded;
        }
        catch (Exception ex)
        {
            Log.Error($"Reading mod data for {location.FileName} failed; mods start without it and nothing is stored for this town, so it is not overwritten. Load the save again to retry. {ex.Message}");
            return LoadedData.Unknown;
        }
    }

    /// <summary>
    /// Logs that a companion file can't be opened, and notes the save to be read again.
    /// </summary>
    /// <param name="location">The save being loaded.</param>
    /// <param name="name">The locked file's name, for the log.</param>
    /// <param name="lastTry">True when there is no further try, so the town runs without its mod data.</param>
    private void ReportLocked(
        SaveLocation location,
        string name,
        bool lastTry
    )
    {
        if (lastTry)
        {
            Log.Error($"{name} still can't be opened and there is no other copy. Mods start without their data and nothing is stored for this town, so it is not overwritten. Close the program that is using it, then load the save again before saving.");
            return;
        }

        _lockedLoad = location;
        Log.Warning($"{name} can't be opened, probably because another program is using it. Trying again once the town is ready.");
    }

    /// <summary>
    /// Copies a damaged file away so the next save may replace it, or returns false when it has to stay.
    /// </summary>
    /// <param name="file">The companion file as it was read.</param>
    private bool SetAsideIfDamaged(StoredFile<CompanionFile> file)
    {
        if (file.Damaged == null)
        {
            return true;
        }

        string name = Path.GetFileName(file.Path);
        try
        {
            string kept = KeepFile(
                _currentSaveLabel,
                name,
                file.Damaged
            );
            _damagedKept.Add(DamageKey(file));
            Log.Error($"{name} is damaged or from a newer SaveData version, and there is no other copy. Mods start without their data for this town; the file is kept at {kept}.");
            return true;
        }
        catch (Exception ex)
        {
            Log.Error($"{name} is damaged or from a newer SaveData version, and it could not be copied away ({ex.Message}). Nothing is stored for this town, so it is not overwritten.");
            return false;
        }
    }

    /// <summary>
    /// Copies a damaged file away before a save replaces it, or returns false when that didn't work.
    /// </summary>
    /// <param name="location">The save the game has written.</param>
    /// <param name="file">
    /// The file as it was read. One that isn't damaged, or was already copied, needs nothing.
    /// </param>
    /// <param name="error">The reason it could not be copied, or null when the method returns true.</param>
    private bool TryKeepDamaged(
        SaveLocation location,
        StoredFile<CompanionFile> file,
        out string error
    )
    {
        error = null;
        if (file.Damaged == null || _damagedKept.Contains(DamageKey(file)))
        {
            return true;
        }

        string name = Path.GetFileName(file.Path);
        try
        {
            string kept = KeepFile(
                LabelFor(location),
                name,
                file.Damaged
            );
            _damagedKept.Add(DamageKey(file));
            Log.Warning($"{name} was damaged or from a newer SaveData version and is replaced now; a copy is kept at {kept}.");
            return true;
        }
        catch (Exception ex)
        {
            error = $"it is damaged and could not be copied away: {ex.Message}";
            return false;
        }
    }

    /// <summary>
    /// Copies a slot's mod data away when a save without any is about to replace it.
    /// </summary>
    /// <param name="location">The save the game is writing; null does nothing.</param>
    private void KeepOrphan(SaveLocation location)
    {
        if (location == null || _orphansKept.Contains(LabelFor(location)))
        {
            return;
        }

        foreach (string path in new[]
        {
            location.CompanionPath,
            _configStore.PathFor(
                location.Town,
                location.FileName
            ),
        })
        {
            if (!File.Exists(path))
            {
                continue;
            }

            string name = Path.GetFileName(path);
            try
            {
                string kept = KeepFile(
                    LabelFor(location),
                    name,
                    SaveFileStore.ReadShared(path)
                );
                _orphansKept.Add(LabelFor(location));
                Log.Warning($"{name} belongs to the save that {location.FileName} replaces now; a copy is kept at {kept}.");
                return;
            }
            catch (Exception ex)
            {
                Log.Warning($"Could not keep a copy of {name}, which belongs to the save that {location.FileName} replaces now: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Copies a whole companion file to the folder for unreadable data and returns the copy's path.
    /// </summary>
    /// <param name="label">Names the save the file belongs to; becomes part of the subfolder's name.</param>
    /// <param name="name">The original file's name, which the copy's name includes.</param>
    /// <param name="contents">The file's bytes.</param>
    private string KeepFile(
        string label,
        string name,
        byte[] contents
    )
    {
        return _unreadable.Keep(
            "mod-data-file_" + label,
            name,
            contents,
            DateTime.Now
        );
    }

    /// <summary>
    /// Has one mod take its changes out, and puts its data into the save. If that fails, the save keeps the data stored
    /// last.
    /// </summary>
    /// <param name="entry">The mod saved data to ask.</param>
    /// <param name="session">The save to put the data into.</param>
    private void Collect(
        IOpenEntry entry,
        SaveSession session
    )
    {
        string id = entry.Id;
        string data;
        entry.HoldOut.Begin(
            Log,
            id
        );
        try
        {
            data = entry.BeginSave();
        }
        catch (Exception ex)
        {
            session.NotClean.Add(id);
            LogFailure(
                $"{id} failed while the game saved; this save keeps the data it stored last",
                ex
            );
            entry.HoldOut.End();
            TryEndSave(entry);
            return;
        }

        session.Collected.Add(entry);
        IReadOnlyList<string> leftIn = entry.HoldOut.LeftIn;
        if (entry.SavingFailed || leftIn.Count > 0)
        {
            session.NotClean.Add(leftIn.Count > 0 ? $"{id} ({string.Join(", ", leftIn)})" : id);
        }

        if (session.World?.Loaded.Contains(id) != true)
        {
            return;
        }

        if (string.IsNullOrEmpty(data))
        {
            session.Entries.Remove(id);
            return;
        }

        if (session.Entries.TryGetValue(
            id,
            out StoredEntry before
        ) && before.Data == data)
        {
            // Unchanged, so the mod version that wrote it stays too.
            return;
        }

        StoredEntry stored;
        try
        {
            stored = new StoredEntry(
                data,
                _versionOfMod(EntryRegistry.OwnerOf(id))
            );
            CompanionFile.CheckEntry(
                id,
                stored
            );
        }
        catch (Exception ex)
        {
            LogFailure(
                $"{id} has data that can't be stored; this save keeps the data it stored last, and other mods are not affected",
                ex
            );
            return;
        }

        session.Entries[id] = stored;
        CheckSize(
            id,
            data
        );
    }

    /// <summary>
    /// Tells one mod that the game has collected its data, logging any error.
    /// </summary>
    /// <param name="entry">The mod saved data to tell.</param>
    private void TryEndSave(IOpenEntry entry)
    {
        try
        {
            entry.EndSave();
        }
        catch (Exception ex)
        {
            LogFailure(
                $"{entry.Id} failed after a save",
                ex
            );
        }
    }

    /// <summary>
    /// Logs an exception as an error, with its stack trace when it can be printed.
    /// </summary>
    /// <param name="what">The start of the log line, saying which step failed.</param>
    /// <param name="ex">The exception that was caught.</param>
    private void LogFailure(
        string what,
        Exception ex
    )
    {
        Log.Error($"{what}: {ExceptionText.Of(ex)}");
    }

    /// <summary>
    /// Gives all mods the data of a town, and raises their Loaded events once every mod has its own.
    /// </summary>
    /// <param name="world">The world that is running now.</param>
    private void Deliver(RunningWorld world)
    {
        var asked = new HashSet<IOpenEntry>();
        var ready = new List<IOpenEntry>();
        IOpenEntry next;

        // An Upgrade function may open or close entries, which changes the list while it is walked.
        while ((next = _entries.Find(entry => !asked.Contains(entry))) != null)
        {
            asked.Add(next);
            if (TryTakeIn(
                next,
                world
            ))
            {
                ready.Add(next);
            }
        }

        world.Delivered = true;

        // What a mod adds to the town is created from its data. Every other mod may look for it, so it comes later.
        ILookup<bool, IOpenEntry> entries = ready.ToLookup(entry => Filler?.IsOwner(EntryRegistry.OwnerOf(entry.Id)) == true);
        foreach (IOpenEntry entry in entries[true])
        {
            RaiseLoaded(
                entry,
                world
            );
        }

        FillTown();
        foreach (IOpenEntry entry in entries[false])
        {
            RaiseLoaded(
                entry,
                world
            );
        }
    }

    /// <summary>
    /// Creates what mods added to the town. If that throws, the other mods still get their data.
    /// </summary>
    private void FillTown()
    {
        try
        {
            Filler?.Fill();
        }
        catch (Exception ex)
        {
            LogFailure(
                "What mods added to this town could not be created",
                ex
            );
        }
    }

    /// <summary>
    /// Gives one mod its stored data, or returns false when that throws. Saves then keep the data unchanged.
    /// </summary>
    /// <param name="entry">The mod saved data that gets the text.</param>
    /// <param name="world">The world that is running now.</param>
    private bool TryTakeIn(
        IOpenEntry entry,
        RunningWorld world
    )
    {
        string data = world.For(entry.Id);
        try
        {
            entry.TakeIn(
                data,
                world.Kind,
                world.LoadProblem == null ? null : new SaveDataError(
                    SaveDataProblem.FileUnreadable,
                    world.LoadProblem
                )
            );
            return true;
        }
        catch (Exception ex)
        {
            LogFailure(
                $"{entry.Id} failed to take in its data",
                ex
            );
            if (data != null)
            {
                Log.Warning($"{entry.Id}: saves keep the data this town was loaded with; changes made now are not stored.");
            }

            return false;
        }
    }

    /// <summary>
    /// Tells one mod that its data is there. From here on, saves take it from the mod.
    /// </summary>
    /// <param name="entry">The mod saved data.</param>
    /// <param name="world">The world that is running now.</param>
    private void RaiseLoaded(
        IOpenEntry entry,
        RunningWorld world
    )
    {
        world.Loaded.Add(entry.Id);
        entry.RaiseLoaded();
    }

    /// <summary>
    /// Warns once, right after a world starts, about stored data whose mod has nothing registered.
    /// </summary>
    /// <param name="world">The world that just started.</param>
    private void ReportMissingMods(RunningWorld world)
    {
        List<string> missing = world.Stored
            .Where(entry => !_closed.Contains(entry.Key) && !_entries.Any(open => EntryRegistry.OwnerOf(open.Id) == EntryRegistry.OwnerOf(entry.Key)))
            .Select(entry => entry.Value.ModVersion == null ? entry.Key : $"{entry.Key} {entry.Value.ModVersion}")
            .ToList();
        if (missing.Count > 0)
        {
            Log.Warning($"This town has data from mods that are not loaded: {string.Join(", ", missing)}. It is kept with every save until they are back.");
        }
    }

    /// <summary>
    /// Logs what was found for a save, or that the save itself could not be read.
    /// </summary>
    /// <param name="location">The save being loaded.</param>
    /// <param name="loaded">The data that was picked for it.</param>
    /// <param name="companion">Contents of its companion file, or null when there are none.</param>
    private void LogLoading(
        SaveLocation location,
        LoadedData loaded,
        CompanionFile companion
    )
    {
        if (!loaded.IsKnown)
        {
            Log.Error($"{location.FileName} was not found or is in a format SaveData does not know; mods start without data and nothing is stored for this town.");
            return;
        }

        Log.Info($"Loading {location.FileName}: mod data for {loaded.Count} mods (from {loaded.Source}).");
        foreach (KeyValuePair<string, StoredEntry> entry in loaded.Entries)
        {
            Log.Detail($"{entry.Key} (written by version {entry.Value.ModVersion ?? "unknown"}): {Encoding.UTF8.GetByteCount(entry.Value.Data ?? string.Empty) / 1024.0:0.#} KB in this save.");
        }

        if (companion != null && loaded == LoadedData.None)
        {
            Log.Info($"{Path.GetFileName(location.CompanionPath)} has no record for this save (saved without mod data, or written for another save).");
        }
    }

    /// <summary>
    /// Writes the companion file. If that fails, the data goes under BepInEx/config and the write is retried every
    /// second. Returns false when it could not be written there either.
    /// </summary>
    /// <param name="location">The save the data belongs to.</param>
    /// <param name="record">The mod data for that save.</param>
    private bool StoreInCompanion(
        SaveLocation location,
        CompanionRecord record
    )
    {
        _retries.Remove(
            location.CompanionPath,
            out CompanionWrite waiting
        );
        var write = new CompanionWrite(
            location,
            record,
            waiting?.Record
        );
        if (TryStore(
            write,
            out string error
        ))
        {
            return true;
        }

        // The copy is written now: the player may quit before a retry works.
        _retries[location.CompanionPath] = write;
        bool kept = record.Entries.Count > 0 && WriteConfigCopy(
            location,
            record
        );
        Log.Warning($"Could not write {Path.GetFileName(location.CompanionPath)} ({error}); trying again every second. "
            + (kept ? "Until then its data is kept under BepInEx/config on this PC." : "Until then this save has no mod data."));
        return kept || record.Entries.Count == 0;
    }

    /// <summary>
    /// Stores the data under BepInEx/config, for when companion files can't be used, and removes the save's companion
    /// file. Returns false when it could not be written.
    /// </summary>
    /// <param name="location">The save the data belongs to.</param>
    /// <param name="record">The mod data for that save. Without any, the copy is deleted instead.</param>
    private bool StoreInConfig(
        SaveLocation location,
        CompanionRecord record
    )
    {
        bool stored = true;
        if (record.Entries.Count == 0)
        {
            TryDeleteConfigCopy(
                location.Town,
                location.FileName
            );
        }
        else
        {
            stored = WriteConfigCopy(
                location,
                record
            );
            if (stored)
            {
                Log.Info($"Stored mod data for {record.Entries.Count} mods under BepInEx/config for {location.FileName}.");
            }
        }

        _retries.Remove(location.CompanionPath);
        if (TryKeepDamaged(
            location,
            CompanionStore.Inspect(location.CompanionPath),
            out _
        ))
        {
            TryDeleteCompanion(location.CompanionPath);
        }

        return stored;
    }

    /// <summary>
    /// Tries every failed write again and forgets those that work now.
    /// </summary>
    private void RetryWrites()
    {
        foreach (CompanionWrite write in _retries.Values.ToList())
        {
            if (TryStore(
                write,
                out _
            ))
            {
                _retries.Remove(write.Location.CompanionPath);
            }
        }
    }

    /// <summary>
    /// Writes one companion file, or deletes it when it would be empty. Returns false when the file can't be written
    /// now.
    /// </summary>
    /// <param name="write">The mod data to write, and the save it belongs to.</param>
    /// <param name="error">The reason the file could not be written, or null when the method returns true.</param>
    private bool TryStore(
        CompanionWrite write,
        out string error
    )
    {
        SaveLocation location = write.Location;
        CompanionRecord newest = write.Record;

        // Worked out on every try, because the save on disk and the companion may have changed since.
        StoredFile<CompanionFile> companion = CompanionStore.Inspect(location.CompanionPath);
        if (companion.IsLocked)
        {
            error = "another program is using it";
            return false;
        }

        if (!TryKeepDamaged(
            location,
            companion,
            out error
        ) || !TryKeepDamaged(
            location,
            _configStore.Inspect(
                location.Town,
                location.FileName
            ),
            out error
        ))
        {
            return false;
        }

        CompanionFile existing = companion.Contents ?? new CompanionFile();
        if (write.Earlier != null)
        {
            existing.Records.Insert(
                0,
                write.Earlier
            );
        }

        string onDisk = SaveFileStore.TryReadHeaderHash(
            location.SavePath,
            out string hash
        ) ? hash : null;
        CompanionFile next = CompanionFile.Next(
            newest,
            existing,
            onDisk
        );
        next.SaveDataVersion = _version;
        if (next.Records.All(record => record.Entries.Count == 0))
        {
            TryDeleteCompanion(location.CompanionPath);
            TryDeleteConfigCopy(
                location.Town,
                location.FileName
            );
            return true;
        }

        try
        {
            CompanionStore.Write(
                location.CompanionPath,
                next,
                _settings.ReadableFiles
            );
        }
        catch (IOException ex)
        {
            error = ex.Message;
            return false;
        }
        catch (UnauthorizedAccessException ex)
        {
            error = ex.Message;
            return false;
        }

        Log.Info($"Stored mod data for {newest.Entries.Count} mods in {Path.GetFileName(location.CompanionPath)}.");
        TryDeleteConfigCopy(
            location.Town,
            location.FileName
        );
        return true;
    }

    /// <summary>
    /// Logs how large a mod's saved data is, and warns once per session when it is above the size in the settings.
    /// </summary>
    /// <param name="modId">The saved data's ID.</param>
    /// <param name="data">The mod saved data, measured as UTF-8.</param>
    private void CheckSize(
        string modId,
        string data
    )
    {
        int bytes = Encoding.UTF8.GetByteCount(data);
        Log.Detail($"{modId}: {bytes / 1024.0:0.#} KB in this save.");
        if (_settings.WarnAboveBytes > 0 && bytes > _settings.WarnAboveBytes && _sizeWarned.Add(modId))
        {
            Log.Warning($"{modId} stores {bytes / 1024} KB per save, more than the {_settings.WarnAboveBytes / 1024} KB warning size. Large data makes saving slower and uses Steam Cloud space. (Shown once per session.)");
        }
    }

    /// <summary>
    /// Writes the copy under BepInEx/config, or logs why and returns false.
    /// </summary>
    /// <param name="location">The save the data belongs to.</param>
    /// <param name="record">The mod data for that save; it becomes the copy's only record.</param>
    private bool WriteConfigCopy(
        SaveLocation location,
        CompanionRecord record
    )
    {
        try
        {
            var file = new CompanionFile { SaveDataVersion = _version };
            file.Records.Add(record);
            _configStore.Write(
                location.Town,
                location.FileName,
                file,
                _settings.ReadableFiles
            );
            Log.Detail($"Copy of the mod data for {location.FileName} written under BepInEx/config ({record.Entries.Count} mods).");
            return true;
        }
        catch (Exception ex)
        {
            Log.Warning($"Copy of the mod data for {location.FileName} under BepInEx/config not written: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Deletes a companion file if there is one, logging any failure.
    /// </summary>
    /// <param name="path">Path of the companion file; null does nothing.</param>
    private void TryDeleteCompanion(string path)
    {
        try
        {
            if (CompanionStore.Delete(path))
            {
                Log.Info($"Removed {Path.GetFileName(path)}.");
            }
        }
        catch (Exception ex)
        {
            Log.Warning($"Could not remove {Path.GetFileName(path)}: {ex.Message}");
        }
    }

    /// <summary>
    /// Deletes a save's copy under BepInEx/config if there is one, logging any failure.
    /// </summary>
    /// <param name="town">The town's folder name.</param>
    /// <param name="fileName">The save's file name.</param>
    private void TryDeleteConfigCopy(
        string town,
        string fileName
    )
    {
        try
        {
            _configStore.Delete(
                town,
                fileName
            );
        }
        catch (Exception ex)
        {
            Log.Warning($"Old copy for {fileName} under BepInEx/config not removed: {ex.Message}");
        }
    }

    /// <summary>
    /// A companion file that still has to be written, kept so a failed write can be tried again.
    /// </summary>
    private sealed class CompanionWrite
    {
        /// <summary>
        /// Notes what to write for one save.
        /// </summary>
        /// <param name="location">The save the data belongs to.</param>
        /// <param name="record">The mod data for that save.</param>
        /// <param name="earlier">
        /// The record of an earlier write to the same file that was still waiting, or null.
        /// </param>
        public CompanionWrite(
            SaveLocation location,
            CompanionRecord record,
            CompanionRecord earlier
        )
        {
            Location = location;
            Record = record;
            Earlier = earlier;
        }

        /// <summary>
        /// The save the data belongs to; its companion path is where the file goes.
        /// </summary>
        public SaveLocation Location { get; }

        /// <summary>
        /// The mod data for that save.
        /// </summary>
        public CompanionRecord Record { get; }

        /// <summary>
        /// The record of the save before, when that one never reached the file either.
        /// </summary>
        public CompanionRecord Earlier { get; }
    }
}
