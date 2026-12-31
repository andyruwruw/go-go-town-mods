using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace GoGoTownMods.ConveyorBelts.Core.Coop;

/// <summary>
/// The messages from the host to its guests, as bytes. The first byte says what one is about, and the second one which
/// version of it, so that computers with other versions of the mod leave it alone.
/// </summary>
internal static class CoopMessage
{
    /// <summary>
    /// The first byte of a message with the host's settings.
    /// </summary>
    private const byte Settings = 1;

    /// <summary>
    /// The first byte of a message about the belts.
    /// </summary>
    private const byte Belts = 2;

    /// <summary>
    /// The version of all messages. Raise it when one changes.
    /// </summary>
    private const byte Version = 1;

    /// <summary>
    /// Writes a message with settings.
    /// </summary>
    /// <param name="settings">The values by the name of the setting.</param>
    public static byte[] Write(Dictionary<string, int> settings)
    {
        return Write(
            Settings,
            writer => writer.Write(JsonSerializer.Serialize(settings))
        );
    }

    /// <summary>
    /// Writes a message about the belts.
    /// </summary>
    /// <param name="batch">The message.</param>
    public static byte[] Write(BeltBatch batch)
    {
        return Write(
            Belts,
            writer => new BatchWriter(writer).Write(batch)
        );
    }

    /// <summary>
    /// Reads a message with settings, or returns false when it is something else.
    /// </summary>
    /// <param name="data">The bytes.</param>
    /// <param name="settings">The values by the name of the setting.</param>
    public static bool TryRead(
        byte[] data,
        out Dictionary<string, int> settings
    )
    {
        return TryRead(
            data,
            Settings,
            reader => JsonSerializer.Deserialize<Dictionary<string, int>>(reader.ReadString()),
            out settings
        );
    }

    /// <summary>
    /// Reads a message about the belts, or returns false when it is something else.
    /// </summary>
    /// <param name="data">The bytes.</param>
    /// <param name="batch">The message.</param>
    public static bool TryRead(
        byte[] data,
        out BeltBatch batch
    )
    {
        return TryRead(
            data,
            Belts,
            reader => new BatchReader(reader).Read(),
            out batch
        );
    }

    /// <summary>
    /// Writes a message.
    /// </summary>
    /// <param name="about">Its first byte.</param>
    /// <param name="write">Writes the rest.</param>
    private static byte[] Write(
        byte about,
        Action<BinaryWriter> write
    )
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(about);
        writer.Write(Version);
        write(writer);
        writer.Flush();
        return stream.ToArray();
    }

    /// <summary>
    /// Reads a message, or returns false when it is about something else, damaged, or from another version.
    /// </summary>
    /// <param name="data">The bytes.</param>
    /// <param name="about">The first byte it needs to have.</param>
    /// <param name="read">Reads the rest.</param>
    /// <param name="message">The message, or null.</param>
    private static bool TryRead<T>(
        byte[] data,
        byte about,
        Func<BinaryReader, T> read,
        out T message
    )
        where T : class
    {
        message = null;
        if (data.Length < 2 || data[0] != about || data[1] != Version)
        {
            return false;
        }

        try
        {
            using var stream = new MemoryStream(
                data,
                2,
                data.Length - 2
            );
            using var reader = new BinaryReader(stream);
            message = read(reader);
        }
        catch (Exception ex) when (ex is IOException or FormatException or JsonException or ArgumentException)
        {
            // Damaged. The caller says so.
        }

        return message != null;
    }
}
