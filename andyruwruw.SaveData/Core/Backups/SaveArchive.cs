using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// Backs up whole saves together with their mod data, so a player can go back when a mod breaks a town.
///
/// The copies are in the ModSaveBackups folder next to Saves, where the game doesn't list them. They end in .bak, so
/// Steam Cloud doesn't sync them.
/// </summary>
internal sealed class SaveArchive
{
    /// <summary>
    /// Name of the folder, next to the game's Saves folder, that holds all copies.
    /// </summary>
    public const string FolderName = "ModSaveBackups";

    /// <summary>
    /// Added to the name of every copied file, so Steam Cloud does not sync it.
    /// </summary>
    public const string Suffix = ".bak";

    /// <summary>
    /// Part of a copy's name when the save had no mod data.
    /// </summary>
    public const string NoModData = "_no-mod-data";

    /// <summary>
    /// Returns the folder that holds all copies.
    /// </summary>
    private readonly Func<string> _root;

    /// <summary>
    /// Creates the archive without touching the disk.
    /// </summary>
    /// <param name="root">Returns the folder that holds all copies, with one subfolder per town.</param>
    public SaveArchive(Func<string> root)
    {
        _root = root;
    }

    /// <summary>
    /// Lists a town's copies, newest first.
    /// </summary>
    /// <param name="folder">The town's folder in the archive.</param>
    private static IEnumerable<string> CopiesIn(string folder)
    {
        return Directory.GetFiles(
            folder,
            "*" + Suffix
        )
            .Where(path => !path.EndsWith(
                CompanionStore.Extension + Suffix,
                StringComparison.OrdinalIgnoreCase
            ))
            .OrderByDescending(
                Path.GetFileName,
                StringComparer.Ordinal
            );
    }

    /// <summary>
    /// Returns the path for the companion file of a copied save.
    /// </summary>
    /// <param name="copy">Path of the copied save, ending in <see cref="Suffix"/>.</param>
    private static string CompanionOf(string copy)
    {
        return CompanionStore.PathFor(copy.Substring(
            0,
            copy.Length - Suffix.Length
        )) + Suffix;
    }

    /// <summary>
    /// Writes a file under a temp name and then renames it, so there is never half a copy.
    /// </summary>
    /// <param name="bytes">The whole contents.</param>
    /// <param name="to">The final path; a file already there is replaced.</param>
    private static void Write(
        byte[] bytes,
        string to
    )
    {
        string temp = to + ".tmp";
        File.WriteAllBytes(
            temp,
            bytes
        );
        File.Move(
            temp,
            to,
            true
        );
    }

    /// <summary>
    /// Copies the save and returns the copy's path, or null when the save is not complete.
    ///
    /// Keeps the town's newest <paramref name="keep"/> copies, plus the newest one without any mod data.
    /// </summary>
    /// <param name="location">The save to copy, along with its companion file if it has one.</param>
    /// <param name="configCopy">
    /// Path of its mod data under BepInEx/config, copied instead when only that file has the data for this save.
    /// </param>
    /// <param name="hasModData">True when the save has, or may have, mod data.</param>
    /// <param name="keep">Number of copies to keep for the town, at least 1.</param>
    /// <param name="now">Local time, which starts the copy's name.</param>
    public string Keep(
        SaveLocation location,
        string configCopy,
        bool hasModData,
        int keep,
        DateTime now
    )
    {
        if (!File.Exists(location.SavePath))
        {
            return null;
        }

        byte[] save = SaveFileStore.ReadShared(location.SavePath);
        if (!SaveFileLayout.TryParse(
            save,
            out SaveFileLayout layout
        ))
        {
            return null;
        }

        string folder = Path.Combine(
            _root(),
            string.IsNullOrEmpty(location.Town) ? "unknown-town" : location.Town
        );
        Directory.CreateDirectory(folder);
        string headerHash = SaveFingerprint.Hash(layout.Meta(save));
        string id = "_" + headerHash.Substring(
            0,
            8
        );
        string name = $"{now:yyyy-MM-dd_HH-mm-ss}_{Path.GetFileNameWithoutExtension(location.FileName)}{id}{(hasModData ? string.Empty : NoModData)}";
        string copy = Path.Combine(
            folder,
            name + Path.GetExtension(location.SavePath) + Suffix
        );
        Write(
            save,
            copy
        );
        string modData = new[] { location.CompanionPath, configCopy }
            .FirstOrDefault(path => CompanionStore.Read(path)?.Find(headerHash) != null) ?? location.CompanionPath;
        if (File.Exists(modData))
        {
            Write(
                SaveFileStore.ReadShared(modData),
                CompanionOf(copy)
            );
        }

        List<string> older = CopiesIn(folder).Where(path => path != copy).ToList();
        string newestWithoutModData = hasModData ? older.FirstOrDefault(path => Path.GetFileName(path).Contains(NoModData)) : copy;
        ILookup<bool, string> bySameSave = older.ToLookup(path => Path.GetFileName(path).Contains(id));
        foreach (string path in bySameSave[true].Concat(bySameSave[false].Skip(keep - 1)))
        {
            if (path != newestWithoutModData)
            {
                File.Delete(path);
                File.Delete(CompanionOf(path));
            }
        }

        return copy;
    }
}
