using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GoGoTownMods.SaveData.Core.Towns;

/// <summary>
/// Everything an import sends: the town's newest save, its companion file, and its profile, unchanged.
/// </summary>
internal sealed class TownPackage
{
    /// <summary>
    /// The file that makes a folder a town for the game.
    /// </summary>
    public const string ProfileName = "profile.json";

    /// <summary>
    /// The size of a SHA-256 hash in bytes.
    /// </summary>
    private const int HashLength = 32;

    /// <summary>
    /// The longest file or folder name that is accepted.
    /// </summary>
    private const int MaxNameLength = 100;

    /// <summary>
    /// The characters Windows doesn't allow in a file name, listed so the check is the same everywhere.
    /// </summary>
    private const string ForbiddenCharacters = "<>:\"/\\|?*";

    /// <summary>
    /// Reads the newest complete save of a town, or returns null when it has none. Throws when a file is busy.
    /// </summary>
    /// <param name="folder">The town's folder.</param>
    public static TownPackage FromFolder(string folder)
    {
        string profile = Path.Combine(
            folder,
            ProfileName
        );
        if (!File.Exists(profile))
        {
            return null;
        }

        foreach (string path in Directory.GetFiles(
            folder,
            "*" + CompanionStore.DefaultSaveExtension
        ).OrderByDescending(File.GetLastWriteTimeUtc))
        {
            byte[] save = SaveFileStore.ReadShared(path);
            if (SaveFileLayout.TryParse(
                save,
                out _
            ))
            {
                string modData = CompanionStore.PathFor(path);
                return new TownPackage
                {
                    Folder = Path.GetFileName(folder),
                    SaveName = Path.GetFileName(path),
                    Save = save,
                    ModData = File.Exists(modData) ? SaveFileStore.ReadShared(modData) : Array.Empty<byte>(),
                    Profile = SaveFileStore.ReadShared(profile),
                };
            }
        }

        return null;
    }

    /// <summary>
    /// Reads what <see cref="ToBytes"/> wrote on another machine. Returns null when something was changed on the way,
    /// or when it is not a town the game could load, and throws when the bytes end too early.
    /// </summary>
    /// <param name="bytes">All bytes that arrived.</param>
    public static TownPackage FromBytes(byte[] bytes)
    {
        if (bytes.Length < HashLength || !SHA256.HashData(bytes.AsSpan(HashLength)).AsSpan().SequenceEqual(bytes.AsSpan(
            0,
            HashLength
        )))
        {
            return null;
        }

        using var reader = new BinaryReader(new MemoryStream(
            bytes,
            HashLength,
            bytes.Length - HashLength
        ));
        var town = new TownPackage
        {
            Folder = reader.ReadString(),
            SaveName = reader.ReadString(),
            Save = reader.ReadBytes(reader.ReadInt32()),
            ModData = reader.ReadBytes(reader.ReadInt32()),
            Profile = reader.ReadBytes(reader.ReadInt32()),
        };
        return IsFileName(town.Folder)
            && IsFileName(town.SaveName)
            && town.SaveName.EndsWith(
                CompanionStore.DefaultSaveExtension,
                StringComparison.OrdinalIgnoreCase
            )
            && SaveFileLayout.TryParse(
                town.Save,
                out _
            )
            && ReadProfile(town.Profile) != null
            ? town
            : null;
    }

    /// <summary>
    /// Reads a town's profile file, or returns null when it is no JSON object. The game could not list such a town.
    /// </summary>
    /// <param name="profile">The contents of the file.</param>
    public static JsonObject ReadProfile(byte[] profile)
    {
        using var reader = new StreamReader(new MemoryStream(profile));
        try
        {
            return JsonNode.Parse(reader.ReadToEnd()) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// True for a plain file or folder name. The names come from another machine, so one that points out of the Saves
    /// folder must not get through.
    /// </summary>
    /// <param name="name">A file or folder name without a path.</param>
    private static bool IsFileName(string name)
    {
        return name.Length > 0
            && name.Length <= MaxNameLength
            && name.Trim(
                ' ',
                '.'
            ) == name
            && !name.Any(letter => char.IsControl(letter) || ForbiddenCharacters.Contains(letter));
    }

    /// <summary>
    /// The name of the town's folder.
    /// </summary>
    public string Folder { get; private set; }

    /// <summary>
    /// The save's file name, such as DWC_Save_1.sav.
    /// </summary>
    public string SaveName { get; private set; }

    /// <summary>
    /// The whole .sav file.
    /// </summary>
    public byte[] Save { get; private set; }

    /// <summary>
    /// The whole companion file, empty when no mod stored anything with this save.
    /// </summary>
    public byte[] ModData { get; private set; }

    /// <summary>
    /// The whole <see cref="ProfileName"/>.
    /// </summary>
    public byte[] Profile { get; private set; }

    /// <summary>
    /// Packs everything into one array of bytes, starting with a hash of the rest.
    /// </summary>
    public byte[] ToBytes()
    {
        var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(new byte[HashLength]);
        writer.Write(Folder);
        writer.Write(SaveName);
        foreach (byte[] file in new[] { Save, ModData, Profile })
        {
            writer.Write(file.Length);
            writer.Write(file);
        }

        writer.Flush();
        byte[] bytes = stream.ToArray();
        SHA256.HashData(bytes.AsSpan(HashLength)).CopyTo(
            bytes,
            0
        );
        return bytes;
    }
}
