using System;

namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// Computes CRC-32 checksums, which <see cref="ModDataTrailer"/> uses to notice a damaged block.
/// </summary>
public static class Crc32
{
    /// <summary>
    /// The CRC of every possible byte, so <see cref="Compute"/> can work a byte at a time.
    /// </summary>
    private static readonly uint[] Table = BuildTable();

    /// <summary>
    /// Returns the CRC-32 of the data.
    /// </summary>
    /// <param name="data">The bytes to check, all at once.</param>
    public static uint Compute(ReadOnlySpan<byte> data)
    {
        uint crc = 0xFFFFFFFFu;
        foreach (byte value in data)
        {
            crc = Table[(crc ^ value) & 0xFF] ^ (crc >> 8);
        }

        return ~crc;
    }

    /// <summary>
    /// Works out the 256 values of <see cref="Table"/>.
    /// </summary>
    private static uint[] BuildTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < table.Length; i++)
        {
            uint entry = i;
            for (int bit = 0; bit < 8; bit++)
            {
                entry = (entry & 1) != 0 ? 0xEDB88320u ^ (entry >> 1) : entry >> 1;
            }

            table[i] = entry;
        }

        return table;
    }
}
