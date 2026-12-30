using System;
using System.Security.Cryptography;

namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// Identifies one exact save, so mod data is only given back to the save it was made for.
///
/// The header hash is known before the game writes the file. The game data hash and length need the finished file.
/// </summary>
public sealed class SaveFingerprint
{
    /// <summary>
    /// Creates a fingerprint from hashes that are already known.
    /// </summary>
    /// <param name="headerHash">Hash of the save's JSON metadata.</param>
    /// <param name="gameDataHash">Hash of every byte the game wrote.</param>
    /// <param name="gameDataLength">Number of bytes the game wrote.</param>
    public SaveFingerprint(
        string headerHash,
        string gameDataHash,
        int gameDataLength
    )
    {
        HeaderHash = headerHash;
        GameDataHash = gameDataHash;
        GameDataLength = gameDataLength;
    }

    /// <summary>
    /// Works out the fingerprint of a save, ignoring bytes after the game's footer.
    /// </summary>
    /// <param name="file">All bytes of the save file.</param>
    /// <param name="layout">The parsed layout of the same file.</param>
    public static SaveFingerprint Of(
        ReadOnlySpan<byte> file,
        SaveFileLayout layout
    )
    {
        return new SaveFingerprint(
            Hash(layout.Meta(file)),
            Hash(file.Slice(
                0,
                layout.GameDataLength
            )),
            layout.GameDataLength
        );
    }

    /// <summary>
    /// Returns the SHA-256 of the data as uppercase hex.
    /// </summary>
    /// <param name="data">The bytes to hash.</param>
    public static string Hash(ReadOnlySpan<byte> data)
    {
        return Convert.ToHexString(SHA256.HashData(data));
    }

    /// <summary>
    /// Hash of the save's JSON metadata, from <see cref="Hash"/>.
    /// </summary>
    public string HeaderHash { get; }

    /// <summary>
    /// Hash of every byte the game wrote, from <see cref="Hash"/>.
    /// </summary>
    public string GameDataHash { get; }

    /// <summary>
    /// Number of bytes the game wrote, footer included.
    /// </summary>
    public int GameDataLength { get; }
}
