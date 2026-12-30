using System;
using System.IO;
using Core.Platform;
using Core.Platform.PC;
using Core.Saving;
using Core.Serialization;
using GoGoTownMods.SaveData.Core.Towns;

namespace GoGoTownMods.SaveData.Towns;

/// <summary>
/// Reads and adds the game's towns on this machine, for importing: the host reads the running town, and a guest adds
/// the new one.
/// </summary>
internal sealed class GameTowns : ITownStore
{
    /// <summary>
    /// The log to write problems to.
    /// </summary>
    private readonly ISaveDataLog _log;

    /// <summary>
    /// Creates the access to the game's towns.
    /// </summary>
    /// <param name="log">The log to write problems to.</param>
    public GameTowns(ISaveDataLog log)
    {
        _log = log;
    }

    /// <summary>
    /// Lets the game read the new town's profile the way it reads all others.
    /// </summary>
    /// <param name="name">The name of the new town's folder.</param>
    private static bool List(string name)
    {
        SaveDataPC platform = SerializationManager.Instance?.SaveLoad?.TryCast<SaveDataPC>();
        Il2CppSystem.Collections.Generic.List<TownProfileInfo> towns = LoadSaveManager.Instance.TownProfiles;
        if (platform == null || towns == null)
        {
            return false;
        }

        bool listed = false;
        Il2CppSystem.Action failed = (Action)(() => { });
        Il2CppSystem.Action<TownProfileInfo> found = (Action<TownProfileInfo>)(town =>
        {
            if (GamePaths.TownName(town) == name)
            {
                towns.Add(town);
                listed = true;
            }
        });
        platform.GetTownProfile(
            name,
            failed,
            found
        );
        return listed;
    }

    /// <summary>
    /// True while a save is on its way to the disk.
    /// </summary>
    public bool IsSaving => LoadSaveManager.Instance.m_saveCommitState != LoadSaveManager.SaveCommitState.None;

    /// <summary>
    /// False when the game already has as many towns as it allows.
    /// </summary>
    public bool HasRoom => LoadSaveManager.Instance.NumTownProfiles < LoadSaveManager.MaxProfileCount;

    /// <summary>
    /// Reads the running town as it was last saved, ready to be sent, or returns null when it was never saved.
    /// </summary>
    public byte[] ReadRunning()
    {
        LoadSaveManager manager = LoadSaveManager.Instance;
        TownProfileInfo profile = GamePaths.ActiveProfile(manager);
        if (string.IsNullOrEmpty(GamePaths.TownName(profile)))
        {
            return null;
        }

        string anySave = GamePaths.FullPath(
            manager.GetFileName(0),
            profile
        );
        return TownPackage.FromFolder(Path.GetDirectoryName(anySave))?.ToBytes();
    }

    /// <summary>
    /// Writes a town into the Saves folder as a new one, adds it to the game's list, and returns its folder's name.
    /// </summary>
    /// <param name="town">The town the host sent.</param>
    /// <param name="isListed">False when the game only notices the town after a restart.</param>
    public string Add(
        TownPackage town,
        out bool isListed
    )
    {
        string name = TownFolder.Create(
            GamePaths.SavesRoot,
            town
        );
        isListed = TryList(name);
        return name;
    }

    /// <summary>
    /// Adds a new town to the game's list of towns. False only means the player has to restart to see it.
    /// </summary>
    /// <param name="name">The name of the new town's folder.</param>
    private bool TryList(string name)
    {
        try
        {
            return List(name);
        }
        catch (Exception ex)
        {
            _log.Warning($"The new town {name} shows up after restarting the game. {ex.GetBaseException().Message}");
            return false;
        }
    }
}
