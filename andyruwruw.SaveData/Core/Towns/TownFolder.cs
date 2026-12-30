using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GoGoTownMods.SaveData.Core.Towns;

/// <summary>
/// Writes an imported town into the game's Saves folder as a new town.
///
/// This is the only place where SaveData creates a .sav file, an unchanged copy of the host's.
/// </summary>
internal static class TownFolder
{
    /// <summary>
    /// Added to the name of a file that is still being written.
    /// </summary>
    private const string TempSuffix = ".tmp";

    /// <summary>
    /// The member of the game's TownProfileInfo that names the town's folder.
    /// </summary>
    private const string FolderMember = "DirName";

    /// <summary>
    /// The member of the game's TownProfileInfo that holds the name the player gave the town.
    /// </summary>
    private const string TitleMember = "DisplayName";

    /// <summary>
    /// Creates the town's folder and files and returns the folder's name. Removes it again and throws when that fails.
    ///
    /// The name is the host's, with a number if this player already has a town of that name. The profile is written
    /// last, because the game ignores a folder without it.
    /// </summary>
    /// <param name="savesRoot">The game's Saves folder.</param>
    /// <param name="town">The town to write.</param>
    public static string Create(
        string savesRoot,
        TownPackage town
    )
    {
        string name = FreeName(
            savesRoot,
            town.Folder
        );
        string folder = Path.Combine(
            savesRoot,
            name
        );
        Directory.CreateDirectory(folder);
        try
        {
            string save = Path.Combine(
                folder,
                town.SaveName
            );
            Write(
                save,
                town.Save
            );
            if (town.ModData.Length > 0)
            {
                Write(
                    CompanionStore.PathFor(save),
                    town.ModData
                );
            }

            Write(
                Path.Combine(
                    folder,
                    TownPackage.ProfileName
                ),
                Rename(
                    town.Profile,
                    name,
                    name.Substring(town.Folder.Length)
                )
            );
            return name;
        }
        catch
        {
            Directory.Delete(
                folder,
                true
            );
            throw;
        }
    }

    /// <summary>
    /// Finds a name that no file or folder has yet: "Town", "Town 2", "Town 3".
    /// </summary>
    /// <param name="savesRoot">The game's Saves folder.</param>
    /// <param name="wanted">The name on the host's machine.</param>
    private static string FreeName(
        string savesRoot,
        string wanted
    )
    {
        string name = wanted;
        for (int number = 2; Directory.Exists(Path.Combine(
            savesRoot,
            name
        )) || File.Exists(Path.Combine(
            savesRoot,
            name
        )); number++)
        {
            name = $"{wanted} {number}";
        }

        return name;
    }

    /// <summary>
    /// Makes the profile fit its new folder, and gives the town a title the player can tell apart. A profile that
    /// already fits stays as it is.
    /// </summary>
    /// <param name="profile">The host's profile file.</param>
    /// <param name="folder">The new folder's name.</param>
    /// <param name="titleSuffix">The text to add to the town's title, such as " 2".</param>
    private static byte[] Rename(
        byte[] profile,
        string folder,
        string titleSuffix
    )
    {
        JsonObject json = TownPackage.ReadProfile(profile);
        bool namesFolder = json.ContainsKey(FolderMember);
        if (titleSuffix.Length == 0 && (!namesFolder || json[FolderMember]?.ToString() == folder))
        {
            return profile;
        }

        if (namesFolder)
        {
            json[FolderMember] = folder;
        }

        if (json[TitleMember] is JsonValue title)
        {
            json[TitleMember] = title.GetValue<string>() + titleSuffix;
        }

        return JsonSerializer.SerializeToUtf8Bytes(json);
    }

    /// <summary>
    /// Writes a file under another name first, so that a half-written one never looks finished.
    /// </summary>
    /// <param name="path">The final path of the file.</param>
    /// <param name="bytes">All of its contents.</param>
    private static void Write(
        string path,
        byte[] bytes
    )
    {
        File.WriteAllBytes(
            path + TempSuffix,
            bytes
        );
        File.Move(
            path + TempSuffix,
            path
        );
    }
}
