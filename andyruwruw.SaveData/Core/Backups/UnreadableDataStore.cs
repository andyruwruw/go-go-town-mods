using System;
using System.IO;
using System.Linq;
using System.Text;

namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// Keeps mod data that can't be read, so the player or the mod's author can recover it.
///
/// The files are at BepInEx/config/&lt;guid&gt;/unreadable/&lt;id&gt;/. Damaged companion files are kept here too.
/// </summary>
public sealed class UnreadableDataStore
{
    /// <summary>
    /// The most files kept for each ID, oldest deleted first.
    /// </summary>
    public const int MaxFilesPerEntry = 20;

    /// <summary>
    /// Folder that holds one subfolder per ID.
    /// </summary>
    private readonly string _root;

    /// <summary>
    /// Creates the store for its folder.
    /// </summary>
    /// <param name="root">Folder to keep the files in.</param>
    public UnreadableDataStore(string root)
    {
        _root = root;
    }

    /// <summary>
    /// Deletes the oldest files, by the time in their names, until <see cref="MaxFilesPerEntry"/> are left.
    /// </summary>
    /// <param name="folder">The folder of one ID.</param>
    private static void Prune(string folder)
    {
        foreach (string old in Directory.GetFiles(
            folder,
            "*.json"
        ).OrderByDescending(
            Path.GetFileName,
            StringComparer.Ordinal
        ).Skip(MaxFilesPerEntry))
        {
            File.Delete(old);
        }
    }

    /// <summary>
    /// Trims a name and replaces slashes and every character a file name can't have with an underscore.
    /// </summary>
    /// <param name="value">The ID or save label.</param>
    private static string Sanitize(string value)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        return new string(value.Trim().Select(c => invalid.Contains(c) || c == '/' ? '_' : c).ToArray());
    }

    /// <summary>
    /// Writes the data to a new file and returns its path, deleting the oldest files above the limit.
    /// </summary>
    /// <param name="entryId">ID of the mod saved data, used as the subfolder's name.</param>
    /// <param name="saveLabel">Name of the save the data came from, used in the file name.</param>
    /// <param name="data">The data as it was found.</param>
    /// <param name="now">Local time, which starts the file name and decides which files are oldest.</param>
    public string Keep(
        string entryId,
        string saveLabel,
        string data,
        DateTime now
    )
    {
        return Keep(
            entryId,
            saveLabel,
            new UTF8Encoding(false).GetBytes(data ?? string.Empty),
            now
        );
    }

    /// <summary>
    /// Writes the data to a new file and returns its path, deleting the oldest files above the limit.
    /// </summary>
    /// <param name="entryId">ID of the mod saved data, used as the subfolder's name.</param>
    /// <param name="saveLabel">Name of the save the data came from, used in the file name.</param>
    /// <param name="data">The data as it was found.</param>
    /// <param name="now">Local time, which starts the file name and decides which files are oldest.</param>
    public string Keep(
        string entryId,
        string saveLabel,
        byte[] data,
        DateTime now
    )
    {
        string folder = Path.Combine(
            _root,
            Sanitize(entryId)
        );
        Directory.CreateDirectory(folder);
        string name = $"{now:yyyyMMdd-HHmmss-fff}_{Sanitize(string.IsNullOrWhiteSpace(saveLabel) ? "unknown-save" : saveLabel)}.json";
        string path = Path.Combine(
            folder,
            name
        );
        File.WriteAllBytes(
            path,
            data
        );
        Prune(folder);
        return path;
    }
}
