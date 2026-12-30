using System;
using System.IO;
using System.Linq;

namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// Stores mod data under BepInEx/config while the companion file next to the save can't be written.
///
/// The copy is at BepInEx/config/&lt;guid&gt;/backups/&lt;town&gt;/&lt;save&gt;.json, and is deleted once the companion
/// file is written.
/// </summary>
public sealed class BackupStore
{
    /// <summary>
    /// Folder that holds one subfolder per town.
    /// </summary>
    private readonly string _root;

    /// <summary>
    /// Creates the store for one folder.
    /// </summary>
    /// <param name="root">Folder to keep the copies in, with one subfolder per town.</param>
    public BackupStore(string root)
    {
        _root = root;
    }

    /// <summary>
    /// Trims a name and replaces every character a file name can't have with an underscore.
    /// </summary>
    /// <param name="value">The town or save name.</param>
    private static string Sanitize(string value)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        return new string(value.Trim().Select(c => invalid.Contains(c) ? '_' : c).ToArray());
    }

    /// <summary>
    /// Builds the path of a save's copy.
    /// </summary>
    /// <param name="town">The town's folder name; null or blank becomes "unknown-town".</param>
    /// <param name="saveFileName">The save's file name; its extension is dropped.</param>
    public string PathFor(
        string town,
        string saveFileName
    )
    {
        string townPart = Sanitize(string.IsNullOrWhiteSpace(town) ? "unknown-town" : town);
        string savePart = Sanitize(Path.GetFileNameWithoutExtension(saveFileName ?? string.Empty));
        if (savePart.Length == 0)
        {
            throw new ArgumentException(
                "A save file name is required.",
                nameof(saveFileName)
            );
        }

        return Path.Combine(
            _root,
            townPart,
            savePart + ".json"
        );
    }

    /// <summary>
    /// Returns the contents of a save's copy, or null when it is missing, locked, or damaged.
    /// </summary>
    /// <param name="town">The town's folder name.</param>
    /// <param name="saveFileName">The save's file name.</param>
    public CompanionFile Read(
        string town,
        string saveFileName
    )
    {
        return Inspect(
            town,
            saveFileName
        ).Contents;
    }

    /// <summary>
    /// Writes a save's copy, or throws when the file can't be written.
    /// </summary>
    /// <param name="town">The town's folder name.</param>
    /// <param name="saveFileName">The save's file name.</param>
    /// <param name="file">The mod data to store.</param>
    /// <param name="indented">True to write line breaks and indentation, for people who read the file.</param>
    public void Write(
        string town,
        string saveFileName,
        CompanionFile file,
        bool indented = false
    )
    {
        string path = PathFor(
            town,
            saveFileName
        );
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temp = path + ".tmp";
        File.WriteAllBytes(
            temp,
            file.ToJsonBytes(indented)
        );
        File.Move(
            temp,
            path,
            true
        );
    }

    /// <summary>
    /// Deletes a save's copy if there is one, or throws when the file is busy.
    /// </summary>
    /// <param name="town">The town's folder name.</param>
    /// <param name="saveFileName">The save's file name.</param>
    public void Delete(
        string town,
        string saveFileName
    )
    {
        string path = PathFor(
            town,
            saveFileName
        );
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    /// <summary>
    /// Reads a save's copy, also in the format of older versions.
    /// </summary>
    /// <param name="town">The town's folder name.</param>
    /// <param name="saveFileName">The save's file name.</param>
    internal StoredFile<CompanionFile> Inspect(
        string town,
        string saveFileName
    )
    {
        return StoredFile<CompanionFile>.Read(
            PathFor(
                town,
                saveFileName
            ),
            bytes => CompanionFile.FromJsonBytes(bytes) ?? ModDataBlock.FromJsonBytes(bytes)?.ToCompanionFile()
        );
    }
}
