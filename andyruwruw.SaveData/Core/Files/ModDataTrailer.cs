using System;
using System.Buffers.Binary;
using System.Text;

namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// Finds the mod data that older versions of this mod added to the end of a .sav. Only the tests use
/// <see cref="Build"/>.
///
/// The block comes after the game's own data: [JSON payload][int32 payload length][uint32 CRC-32 of payload][8-byte
/// magic "GGTSAVD1"].
/// </summary>
public static class ModDataTrailer
{
    /// <summary>
    /// The last 8 bytes of a file that has a block.
    /// </summary>
    public static readonly byte[] Magic = Encoding.ASCII.GetBytes("GGTSAVD1");

    /// <summary>
    /// Size in bytes of the payload length and the CRC, 4 each.
    /// </summary>
    private const int FixedSize = 4 + 4;

    /// <summary>
    /// Size in bytes of a block without its JSON payload.
    /// </summary>
    public static int Overhead => FixedSize + Magic.Length;

    /// <summary>
    /// Returns the game's data with the block appended, the way older versions stored it.
    /// </summary>
    /// <param name="gameData">The whole save as the game wrote it, up to and including its footer.</param>
    /// <param name="block">The block to append; it should already carry the fingerprint of this game data.</param>
    public static byte[] Build(
        ReadOnlySpan<byte> gameData,
        ModDataBlock block
    )
    {
        byte[] payload = block.ToJsonBytes();
        var result = new byte[gameData.Length + payload.Length + Overhead];
        gameData.CopyTo(result);
        int position = gameData.Length;
        payload.CopyTo(result.AsSpan(position));
        position += payload.Length;
        BinaryPrimitives.WriteInt32LittleEndian(
            result.AsSpan(position),
            payload.Length
        );
        position += 4;
        BinaryPrimitives.WriteUInt32LittleEndian(
            result.AsSpan(position),
            Crc32.Compute(payload)
        );
        position += 4;
        Magic.CopyTo(result.AsSpan(position));
        return result;
    }

    /// <summary>
    /// Reads the block at the end of a save, or returns false when there is no valid one for this save.
    /// </summary>
    /// <param name="file">All bytes of the save file.</param>
    /// <param name="layout">The parsed layout of the same file, which says where the game's data ends.</param>
    /// <param name="block">The block, or null when the method returns false.</param>
    public static bool TryRead(
        ReadOnlySpan<byte> file,
        SaveFileLayout layout,
        out ModDataBlock block
    )
    {
        block = null;
        if (file.Length - layout.GameDataLength < Overhead || !file.Slice(file.Length - Magic.Length).SequenceEqual(Magic))
        {
            return false;
        }

        int footer = file.Length - Overhead;
        int payloadLength = BinaryPrimitives.ReadInt32LittleEndian(file.Slice(
            footer,
            4
        ));
        uint crc = BinaryPrimitives.ReadUInt32LittleEndian(file.Slice(
            footer + 4,
            4
        ));
        if (payloadLength <= 0 || footer - payloadLength != layout.GameDataLength)
        {
            return false;
        }

        ReadOnlySpan<byte> payload = file.Slice(
            layout.GameDataLength,
            payloadLength
        );
        if (Crc32.Compute(payload) != crc)
        {
            return false;
        }

        ModDataBlock parsed = ModDataBlock.FromJsonBytes(payload);
        if (parsed == null || string.IsNullOrEmpty(parsed.GameDataHash) || !parsed.BelongsTo(SaveFingerprint.Of(
            file,
            layout
        )))
        {
            return false;
        }

        block = parsed;
        return true;
    }
}
