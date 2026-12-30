using System;
using System.IO;
using System.Linq;

namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// Reads, writes, and deletes companion files, the &lt;save&gt;.mods.dsv next to each .sav.
///
/// The ending makes Steam Cloud sync them, and keeps the game from listing them as saves. Files are written under a
/// temp name first, so there is never half a file.
/// </summary>
public static class CompanionStore
{
    /// <summary>
    /// Takes the place of the save's own extension in a companion file's name.
    /// </summary>
    public const string Extension = ".mods.dsv";

    /// <summary>
    /// Added to a companion file's name while it is being written.
    /// </summary>
    public const string TempSuffix = ".tmp";

    /// <summary>
    /// The extension the game normally uses for saves.
    /// </summary>
    public const string DefaultSaveExtension = ".sav";

    /// <summary>
    /// Returns the path of a save's companion file, in the same folder as the save.
    /// </summary>
    /// <param name="savePath">Path of the save.</param>
    public static string PathFor(string savePath)
    {
        return Path.ChangeExtension(
            savePath,
            Extension
        );
    }

    /// <summary>
    /// Returns the path of the save a companion file belongs to; the reverse of <see cref="PathFor"/>.
    /// </summary>
    /// <param name="companionPath">Path of the companion file; must end in <see cref="Extension"/>.</param>
    /// <param name="saveExtension">The extension of the game's saves, with its dot.</param>
    public static string SavePathFor(
        string companionPath,
        string saveExtension = DefaultSaveExtension
    )
    {
        return companionPath.Substring(
            0,
            companionPath.Length - Extension.Length
        ) + saveExtension;
    }

    /// <summary>
    /// True when the game's own save extension would collide with companion files.
    /// </summary>
    /// <param name="saveExtension">
    /// The extension the game uses for saves, with or without its dot; null never collides.
    /// </param>
    public static bool ConflictsWithSaveExtension(string saveExtension)
    {
        return saveExtension != null && saveExtension.Trim().EndsWith(
            "dsv",
            StringComparison.OrdinalIgnoreCase
        );
    }

    /// <summary>
    /// Returns a companion file's contents, or null when it is missing, locked, or damaged.
    /// </summary>
    /// <param name="path">Path of the companion file.</param>
    public static CompanionFile Read(string path)
    {
        return Inspect(path).Contents;
    }

    /// <summary>
    /// Throws IOException or UnauthorizedAccessException when the file is busy; nothing is left behind.
    /// </summary>
    /// <param name="path">Path of the companion file; a file already there is replaced.</param>
    /// <param name="file">The mod data to store.</param>
    /// <param name="indented">True to write line breaks and indentation, for people who read the file.</param>
    public static void Write(
        string path,
        CompanionFile file,
        bool indented = false
    )
    {
        byte[] bytes = file.ToJsonBytes(indented);
        string temp = path + TempSuffix;
        try
        {
            using (var stream = new FileStream(
                temp,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None
            ))
            {
                stream.Write(
                    bytes,
                    0,
                    bytes.Length
                );
                stream.Flush(true);
            }

            File.Move(
                temp,
                path,
                true
            );
        }
        catch
        {
            SaveFileStore.TryDelete(temp);
            throw;
        }
    }

    /// <summary>
    /// Deletes a companion file, or returns false when there is none. Throws when it is busy.
    /// </summary>
    /// <param name="path">Path of the companion file; null or empty counts as none.</param>
    public static bool Delete(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            return false;
        }

        File.Delete(path);
        return true;
    }

    /// <summary>
    /// Deletes companion files whose save is gone, and leftover temp files. Returns how many were deleted.
    /// </summary>
    /// <param name="savesRoot">The game's Saves folder; its subfolders are searched too.</param>
    /// <param name="saveExtension">The extension of the game's saves, with its dot.</param>
    public static int SweepOrphans(
        string savesRoot,
        string saveExtension = DefaultSaveExtension
    )
    {
        if (!Directory.Exists(savesRoot))
        {
            return 0;
        }

        int deleted = 0;
        foreach (string file in Directory.EnumerateFiles(
            savesRoot,
            "*" + Extension + "*",
            SearchOption.AllDirectories
        ).ToList())
        {
            bool strayTemp = file.EndsWith(
                Extension + TempSuffix,
                StringComparison.OrdinalIgnoreCase
            );
            bool orphan = file.EndsWith(
                Extension,
                StringComparison.OrdinalIgnoreCase
            ) && !File.Exists(SavePathFor(
                file,
                saveExtension
            ));
            if ((strayTemp || orphan) && SaveFileStore.TryDelete(file))
            {
                deleted++;
            }
        }

        return deleted;
    }

    /// <summary>
    /// Reads a companion file and tells a missing, locked, and damaged file apart.
    /// </summary>
    /// <param name="path">Path of the companion file; null counts as missing.</param>
    internal static StoredFile<CompanionFile> Inspect(string path)
    {
        return StoredFile<CompanionFile>.Read(
            path,
            bytes => CompanionFile.FromJsonBytes(bytes)
        );
    }
}
