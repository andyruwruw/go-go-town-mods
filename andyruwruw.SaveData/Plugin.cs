using System;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using GoGoTownMods.SaveData.Core;
using GoGoTownMods.SaveData.Core.Sharing;
using GoGoTownMods.SaveData.Patches;
using GoGoTownMods.SaveData.Props;
using GoGoTownMods.SaveData.Sharing;
using GoGoTownMods.Shared;
using HarmonyLib;
using LaernuTrades.GGTModMenu;
using UnityEngine;

namespace GoGoTownMods.SaveData;

/// <summary>
/// Helps mods store saved data.
/// </summary>
[BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
[BepInDependency("laernutrades.gogotown.modcore")]
[BepInDependency("laernutrades.gogotown.modmenu", ">=1.0.2")]
[BepInProcess("GGT.exe")]
public sealed class Plugin : BasePlugin
{
    /// <summary>
    /// How the mod hooks into the game to store and restore mod data.
    /// 
    /// Named one by one: finding them by attribute would fail as a whole if a game update removed a single type.
    /// </summary>
    private static readonly Type[] StoragePatches =
    {
        typeof(SaveInternalPatch),
        typeof(LoadGamePatch),
        typeof(NewGamePatch),
        typeof(MultiplayerJoinPatch),
        typeof(DeleteSavePatch),
    };

    /// <summary>
    /// Holds all of this mod's patches.
    /// </summary>
    private Harmony _harmony;

    /// <summary>
    /// The current settings.
    /// </summary>
    private readonly SaveDataSettings _settings = new();

    /// <summary>
    /// How many copies of whole saves to keep for each town, made each time it is loaded.
    /// </summary>
    /// <value>
    /// Copies per town, 0 to 50. Defaults to <c>10</c>.
    /// </value>
    private ConfigEntry<int> _saveBackups;

    /// <summary>
    /// Writes companion files with line breaks and indentation, so the player can read or edit them.
    /// </summary>
    /// <value>
    /// True to write readable files. Defaults to <c>false</c>.
    /// </value>
    private ConfigEntry<bool> _readableFiles;

    /// <summary>
    /// Deletes mod data of saves that are gone, and half-written files, when the game starts.
    /// </summary>
    /// <value>
    /// True to delete them. Defaults to <c>true</c>.
    /// </value>
    private ConfigEntry<bool> _cleanUpLeftoverFiles;

    /// <summary>
    /// Writes more to the log for troubleshooting.
    /// </summary>
    /// <value>
    /// True to log more. Defaults to <c>false</c>.
    /// </value>
    private ConfigEntry<bool> _detailedLogging;

    /// <summary>
    /// Warns in the log when one mod stores more than this in a save. Only in the config file, because it is for mod
    /// authors.
    /// </summary>
    /// <value>
    /// Kilobytes, 0 for never. Defaults to <c>256</c>.
    /// </value>
    private ConfigEntry<int> _warnAboveKilobytes;

    /// <summary>
    /// Lets guests in online co-op see the objects placed in the host's town.
    /// </summary>
    /// <value>
    /// True to share or show them. Defaults to <c>true</c>.
    /// </value>
    private ConfigEntry<bool> _shareObjects;

    /// <summary>
    /// Lets guests who may manage the host's town, such as a Vice-Mayor, save a copy of it as their own.
    /// </summary>
    /// <value>
    /// True to let them. Defaults to <c>true</c>.
    /// </value>
    private ConfigEntry<bool> _letGuestsImportTown;

    /// <summary>
    /// Logging tool for this mod.
    /// </summary>
    internal static ManualLogSource Logger { get; private set; }

    /// <summary>
    /// Passes the game's saves and loads on to <see cref="SaveLifecycle"/>, which stores and restores mod data.
    /// </summary>
    internal static SaveDataService Service { get; private set; }

    /// <summary>
    /// Registry for mod typed saved data.
    /// </summary>
    internal static EntryRegistry Entries { get; private set; }

    /// <summary>
    /// The props mods add to the game, or null when this version of the game doesn't allow it.
    /// </summary>
    internal static PropService Props { get; private set; }

    /// <summary>
    /// The channels other mods use to talk to the same mod on other computers.
    /// </summary>
    internal static ChannelHub Channels { get; private set; }

    /// <summary>
    /// Shares objects from mods and town imports with guests in online co-op. Null when a game update broke it.
    /// </summary>
    internal static CoopSharing Sharing { get; private set; }

    /// <summary>
    /// Turns sharing between players off until the game restarts, after an error that would only repeat.
    /// </summary>
    /// <param name="ex">The error that was caught.</param>
    internal static void StopSharing(Exception ex)
    {
        Sharing = null;
        Channels.Close();
        Logger.LogError($"Sharing objects from mods and towns in online co-op does not work with this version of the game. Nothing else is affected. {ex.GetBaseException().Message}");
    }

    /// <summary>
    /// Returns the version of an installed mod, or null when it is not there.
    /// </summary>
    /// <param name="guid">The mod's BepInEx GUID.</param>
    private static string VersionOfMod(string guid)
    {
        return IL2CPPChainloader.Instance.Plugins.TryGetValue(
            guid,
            out BepInEx.PluginInfo plugin
        ) ? plugin.Metadata.Version.ToString() : null;
    }

    /// <summary>
    /// Starts the mod when BepInEx loads it. The game's own objects don't exist yet.
    /// </summary>
    public override void Load()
    {
        Logger = Log;
        BindConfig();
        ApplySettings();

        string configFolder = Path.Combine(
            Paths.ConfigPath,
            PluginInfo.Guid
        );
        var log = new BepInExSaveDataLog(
            Log,
            _settings
        );
        var lifecycle = new SaveLifecycle(
            log,
            _settings,
            PluginInfo.Version,
            VersionOfMod,
            new BackupStore(Path.Combine(
                configFolder,
                "backups"
            )),
            new UnreadableDataStore(Path.Combine(
                configFolder,
                "unreadable"
            )),
            new SaveArchive(() => GamePaths.SaveBackupsRoot)
        );
        Service = new SaveDataService(
            log,
            lifecycle
        );
        Entries = new EntryRegistry(lifecycle);
        Channels = new ChannelHub(log);

        ModMenuApi.RegisterPage(
            PluginInfo.Guid,
            "SAVEDATA MOD"
        )
            .AddHeading("SAVES")
            .AddSlider(
                "save_backups",
                "SAVE BACKUPS PER TOWN",
                _saveBackups,
                0,
                SaveDataSettings.MaxSaveBackups
            )
            .AddToggle(
                "readable_files",
                "READABLE FILES",
                _readableFiles
            )
            .AddToggle(
                "clean_up_leftover_files",
                "CLEAN UP LEFTOVER FILES",
                _cleanUpLeftoverFiles
            )
            .AddHeading("ONLINE CO-OP")
            .AddToggle(
                "share_objects",
                "SHARE OBJECTS ONLINE",
                _shareObjects
            )
            .AddToggle(
                "let_guests_import_town",
                "LET GUESTS IMPORT TOWN",
                _letGuestsImportTown
            )
            .AddHeading("TROUBLESHOOTING")
            .AddToggle(
                "detailed_logging",
                "DETAILED LOGGING",
                _detailedLogging
            );

        ApplyStoragePatches();
        TryPatch(typeof(SettingsPagePatch));
        StartProps();
        StartSharing(log);
        AddComponent<SaveDataRunner>();
        if (_settings.CleanUpLeftoverFiles)
        {
            CleanUpLeftoverFiles();
        }

        Log.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} loaded.");
    }

    /// <summary>
    /// Removes the mod's patches when BepInEx unloads it.
    /// </summary>
    public override bool Unload()
    {
        _harmony?.UnpatchSelf();
        Service = null;
        Entries = null;
        Props = null;
        Channels = null;
        Sharing = null;
        return true;
    }

    /// <summary>
    /// Declares all settings with their defaults and the texts for the config file.
    /// </summary>
    private void BindConfig()
    {
        _saveBackups = Config.Bind(
            "Backups",
            "SaveBackupsPerTown",
            SaveDataSettings.DefaultSaveBackups,
            new ConfigDescription(
                "Every time you load a town, copy that save and its mod data to the ModSaveBackups folder next to the game's Saves folder, and keep this many per town. 0 = off.",
                new AcceptableValueRange<int>(
                    0,
                    SaveDataSettings.MaxSaveBackups
                )
            )
        );
        _readableFiles = Config.Bind(
            "Storage",
            "ReadableFiles",
            false,
            "Write mod data files indented, for reading or editing by hand. Slightly larger files."
        );
        _cleanUpLeftoverFiles = Config.Bind(
            "Maintenance",
            "CleanUpLeftoverFiles",
            true,
            "At game start, delete companion files whose save is gone and temporary files left by an interrupted write."
        );
        _detailedLogging = Config.Bind(
            "Logging",
            "DetailedLogging",
            false,
            "Log every mod's data size at each save and load, and upgrades. For troubleshooting."
        );
        _warnAboveKilobytes = Config.Bind(
            "Logging",
            "WarnAboveKilobytes",
            SaveDataSettings.DefaultWarnAboveKilobytes,
            new ConfigDescription(
                "For mod authors: warn in the log when one mod stores more than this many KB per save. 0 = off.",
                new AcceptableValueRange<int>(
                    0,
                    SaveDataSettings.MaxWarnAboveKilobytes
                )
            )
        );

        _shareObjects = Config.Bind(
            "Multiplayer",
            "ShareObjects",
            true,
            "In online co-op, let guests who have the same mods see and place objects from those mods. As host, turn it off if joining players have trouble. As guest, turn it off to play without them. Counts from the next time someone joins."
        );
        _letGuestsImportTown = Config.Bind(
            "Multiplayer",
            "LetGuestsImportTown",
            true,
            "As host in online co-op, let guests who may manage your town (such as a Vice-Mayor) save a copy of it as their own town, with the IMPORT THIS TOWN button in their pause menu."
        );

        Config.SettingChanged += OnSettingChanged;
    }

    /// <summary>
    /// Applies the settings again when one changes. A named method, because a lambda doesn't compile here.
    /// </summary>
    /// <param name="sender">The config file.</param>
    /// <param name="args">The setting that changed, not used.</param>
    private void OnSettingChanged(
        object sender,
        SettingChangedEventArgs args
    )
    {
        ApplySettings();
    }

    /// <summary>
    /// Copies the config values to where the rest of the mod reads them.
    /// </summary>
    private void ApplySettings()
    {
        _settings.SaveBackups = _saveBackups.Value;
        _settings.ReadableFiles = _readableFiles.Value;
        _settings.CleanUpLeftoverFiles = _cleanUpLeftoverFiles.Value;
        _settings.DetailedLogging = _detailedLogging.Value;
        _settings.ShareObjects = _shareObjects.Value;
        _settings.LetGuestsImportTown = _letGuestsImportTown.Value;
        _settings.WarnAboveBytes = _warnAboveKilobytes.Value * 1024;
    }

    /// <summary>
    /// Hooks into the game's saving and loading, and turns off whatever a broken hook could harm.
    /// </summary>
    private void ApplyStoragePatches()
    {
        _harmony = new Harmony(PluginInfo.Guid);
        foreach (Type patchClass in StoragePatches.Where(patchClass => !TryPatch(patchClass)))
        {
            if (patchClass == typeof(SaveInternalPatch))
            {
                Service.Lifecycle.CanHoldOut = false;
                Log.LogError("Save hook unavailable: mod data is not stored, and mods can't take their changes out of saves.");
            }
            else if (patchClass != typeof(DeleteSavePatch))
            {
                // Without every load hook, a save could be paired with another town's data.
                Service.Lifecycle.TurnStorageOff($"{patchClass.Name} does not work with this version of the game. Existing mod data is left as it was.");
            }
        }
    }

    /// <summary>
    /// Sets up props of mods. Never throws, so a problem here can't cost mods their data.
    /// </summary>
    private void StartProps()
    {
        try
        {
            CreateProps();
        }
        catch (Exception ex)
        {
            Props = null;
            Log.LogError($"Mods can't add props to this version of the game. Mod data is not affected. {ex.GetBaseException().Message}");
        }
    }

    /// <summary>
    /// Creates the prop service and applies its patches. Kept separate so <see cref="StartProps"/> can catch game types
    /// that are missing.
    /// </summary>
    private void CreateProps()
    {
        if (!GuestPatches.All.All(TryPatch))
        {
            throw new InvalidOperationException("Their objects can't be held back from guests without the mods.");
        }

        if (PartIdPatches.All.Count(TryPatch) < PartIdPatches.All.Length)
        {
            Log.LogWarning("Parts of objects from mods get new IDs each time a town is loaded, so what mods store about a part is lost. The objects and their items are not affected.");
        }

        Props = new PropService(
            Service.Lifecycle,
            Entries
        );
    }

    /// <summary>
    /// Sets up sharing in online co-op. When it fails, only sharing is off.
    /// </summary>
    /// <param name="log">The log to write problems to.</param>
    private void StartSharing(ISaveDataLog log)
    {
        if (Props == null)
        {
            return;
        }

        try
        {
            CreateSharing(log);
        }
        catch (Exception ex)
        {
            StopSharing(ex);
        }
    }

    /// <summary>
    /// Creates the link between host and guests and applies its patches. Kept separate for the same reason as
    /// <see cref="CreateProps"/>.
    /// </summary>
    /// <param name="log">The log to write problems to.</param>
    private void CreateSharing(ISaveDataLog log)
    {
        Sharing = new CoopSharing(
            Props,
            Channels,
            _settings,
            log
        );
        if (!TryPatch(typeof(GreetingPatch)))
        {
            Log.LogError("In online co-op, objects in another player's town are not shown, and it can't be imported.");
        }

        if (ImportButtonPatches.All.Count(TryPatch) == 0)
        {
            Log.LogError("The IMPORT THIS TOWN button is not available. Nothing else is affected.");
        }
    }

    /// <summary>
    /// Applies one patch, or returns false when the game no longer has what it patches.
    /// </summary>
    /// <param name="patchClass">A class with a HarmonyPatch attribute.</param>
    private bool TryPatch(Type patchClass)
    {
        try
        {
            _harmony.CreateClassProcessor(patchClass).Patch();
            return true;
        }
        catch (Exception ex)
        {
            Log.LogError($"Patch {patchClass.Name} failed and is disabled: {ex.GetBaseException().Message}");
            return false;
        }
    }

    /// <summary>
    /// Deletes files that nothing needs any more: half-written ones, and mod data of saves that are gone.
    /// </summary>
    private void CleanUpLeftoverFiles()
    {
        try
        {
            string saves = Path.Combine(
                Application.persistentDataPath,
                "Saves"
            );
            int deleted = SaveFileStore.DeleteStrayTempFiles(saves) + CompanionStore.SweepOrphans(saves);
            if (deleted > 0)
            {
                Log.LogInfo($"Removed {deleted} leftover temporary files and companion files of deleted saves.");
            }
        }
        catch (Exception ex)
        {
            Log.LogWarning($"Could not check for leftover temporary files: {ex.Message}");
        }
    }
}
