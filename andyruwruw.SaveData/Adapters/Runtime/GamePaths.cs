using System;
using System.IO;
using Core.Platform;
using Core.Platform.PC;
using Core.Saving;
using Core.Serialization;
using GoGoTownMods.SaveData.Core;
using UnityEngine;

namespace GoGoTownMods.SaveData;

/// <summary>
/// Finds the files and folders the game keeps its saves in.
///
/// It asks the game's own SaveDataPC.GetFullPath first, and falls back to
/// persistentDataPath/Saves/&lt;town&gt;/&lt;file&gt;.
/// </summary>
internal static class GamePaths
{
    /// <summary>
    /// Returns the town whose saves the game works with now, or null when there is none.
    /// </summary>
    /// <param name="manager">The game's save manager; may be null.</param>
    public static TownProfileInfo ActiveProfile(LoadSaveManager manager)
    {
        return manager?._ActiveTownProfile_k__BackingField;
    }

    /// <summary>
    /// The folder the game keeps its saves in, with one folder per town.
    /// </summary>
    public static string SavesRoot => Path.Combine(
        Application.persistentDataPath,
        "Saves"
    );

    /// <summary>
    /// The folder for copies of whole saves, next to the game's Saves folder.
    /// </summary>
    public static string SaveBackupsRoot => Path.Combine(
        Application.persistentDataPath,
        SaveArchive.FolderName
    );

    /// <summary>
    /// Returns the name of the town's folder, or an empty text when it can't be read.
    /// </summary>
    /// <param name="profile">The town; may be null.</param>
    public static string TownName(TownProfileInfo profile)
    {
        try
        {
            return profile?.DirName ?? string.Empty;
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }

    /// <summary>
    /// Returns the full path of a save, or null when there is no file name.
    /// </summary>
    /// <param name="fileName">The save's file name, with or without extension.</param>
    /// <param name="profile">The town the save belongs to.</param>
    public static string FullPath(
        string fileName,
        TownProfileInfo profile
    )
    {
        if (string.IsNullOrEmpty(fileName))
        {
            return null;
        }

        SaveDataPC platform = SerializationManager.Instance?.SaveLoad?.TryCast<SaveDataPC>();
        if (platform != null)
        {
            string path = platform.GetFullPath(
                fileName,
                profile
            );
            if (!string.IsNullOrEmpty(path))
            {
                return path;
            }
        }

        string name = Path.HasExtension(fileName) ? fileName : fileName + ".sav";
        return Path.Combine(
            SavesRoot,
            TownName(profile),
            name
        );
    }
}
