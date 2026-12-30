using System;
using System.Buffers.Binary;
using System.Text;

namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// Finds the parts of a .sav file, read the same way as the game does (SaveDataPC.LoadAsync): its header, and where the
/// game's own data ends.
///
/// The layout is: magic string, int32 format version, int32 length + JSON metadata (only if length &gt; 0), [version
/// &gt;= 23: int32 release mode + build string], int32 length + PNG icon (only if &gt; 0), int32 length + body, then
/// the magic string again as a footer. Strings are BinaryWriter strings (7-bit length prefix).
/// </summary>
public sealed class SaveFileLayout
{
    /// <summary>
    /// The text the game writes at the start and end of every save.
    /// </summary>
    public const string DefaultMagic = "GGT";

    /// <summary>
    /// First format version that has the release mode and build string after the metadata.
    /// </summary>
    public const int ReleaseFieldsVersion = 23;

    /// <summary>
    /// Holds the positions found by <see cref="TryParse"/>.
    /// </summary>
    /// <param name="formatVersion">The save's format version.</param>
    /// <param name="metaOffset">Position of the JSON metadata, in bytes from the start of the file.</param>
    /// <param name="metaLength">Length of the JSON metadata in bytes.</param>
    /// <param name="gameDataLength">Number of bytes from the start of the file to the end of the footer.</param>
    private SaveFileLayout(
        int formatVersion,
        int metaOffset,
        int metaLength,
        int gameDataLength
    )
    {
        FormatVersion = formatVersion;
        MetaOffset = metaOffset;
        MetaLength = metaLength;
        GameDataLength = gameDataLength;
    }

    /// <summary>
    /// Parses a whole save, or returns false when it is not laid out as expected.
    /// </summary>
    /// <param name="file">All bytes of the file; anything after the footer is ignored.</param>
    /// <param name="layout">The layout, or null when the method returns false.</param>
    /// <param name="magic">The text expected at the start and end of the file.</param>
    public static bool TryParse(
        ReadOnlySpan<byte> file,
        out SaveFileLayout layout,
        string magic = DefaultMagic
    )
    {
        layout = null;
        if (!TryParseHeader(
            file,
            out int version,
            out int metaOffset,
            out int metaLength,
            magic
        ))
        {
            return false;
        }

        var reader = new SpanCursor(
            file,
            metaOffset
        );
        if (!reader.TrySkip(metaLength))
        {
            return false;
        }

        if (version >= ReleaseFieldsVersion && (!reader.TryReadInt32(out _) || !reader.TryReadString(out _)))
        {
            return false;
        }

        if (!reader.TryReadInt32(out int iconLength) || (iconLength > 0 && !reader.TrySkip(iconLength))
            || !reader.TryReadInt32(out int bodyLength) || bodyLength < 0 || !reader.TrySkip(bodyLength)
            || !reader.TryReadString(out string footer) || footer != magic)
        {
            return false;
        }

        layout = new SaveFileLayout(
            version,
            metaOffset,
            metaLength,
            reader.Position
        );
        return true;
    }

    /// <summary>
    /// Parses only up to the metadata length, so the header can be found from the first bytes of a file.
    /// </summary>
    /// <param name="data">The file's bytes, or only the first ones.</param>
    /// <param name="formatVersion">The save's format version.</param>
    /// <param name="metaOffset">Position of the JSON metadata, in bytes from the start of the file.</param>
    /// <param name="metaLength">Length of the JSON metadata in bytes; 0 when the save has none.</param>
    /// <param name="magic">The text expected at the start of the file.</param>
    public static bool TryParseHeader(
        ReadOnlySpan<byte> data,
        out int formatVersion,
        out int metaOffset,
        out int metaLength,
        string magic = DefaultMagic
    )
    {
        formatVersion = 0;
        metaOffset = 0;
        metaLength = 0;
        var reader = new SpanCursor(
            data,
            0
        );
        if (!reader.TryReadString(out string head) || head != magic
            || !reader.TryReadInt32(out formatVersion) || formatVersion < 0
            || !reader.TryReadInt32(out int length))
        {
            return false;
        }

        metaOffset = reader.Position;
        metaLength = Math.Max(
            0,
            length
        );
        return true;
    }

    /// <summary>
    /// The format version the game wrote into the save.
    /// </summary>
    public int FormatVersion { get; }

    /// <summary>
    /// Position of the JSON metadata, in bytes from the start of the file.
    /// </summary>
    public int MetaOffset { get; }

    /// <summary>
    /// Length of the JSON metadata in bytes; 0 when the save has none.
    /// </summary>
    public int MetaLength { get; }

    /// <summary>
    /// Number of bytes the game wrote, footer included.
    /// </summary>
    public int GameDataLength { get; }

    /// <summary>
    /// Returns the JSON metadata, the part of a save this mod calls its header.
    /// </summary>
    /// <param name="file">The bytes of the file this layout was parsed from.</param>
    public ReadOnlySpan<byte> Meta(ReadOnlySpan<byte> file)
    {
        return file.Slice(
            MetaOffset,
            MetaLength
        );
    }

    /// <summary>
    /// Reads a save's bytes from front to back, and returns false instead of reading past the end.
    /// </summary>
    private ref struct SpanCursor
    {
        /// <summary>
        /// The bytes being read.
        /// </summary>
        private readonly ReadOnlySpan<byte> _data;

        /// <summary>
        /// Creates a reader that starts at a position in the data.
        /// </summary>
        /// <param name="data">The bytes to read.</param>
        /// <param name="position">Index of the first byte to read.</param>
        public SpanCursor(
            ReadOnlySpan<byte> data,
            int position
        )
        {
            _data = data;
            Position = position;
        }

        /// <summary>
        /// Index of the next byte to read.
        /// </summary>
        public int Position { get; private set; }

        /// <summary>
        /// Moves past some bytes, or returns false when fewer are left.
        /// </summary>
        /// <param name="count">Number of bytes to skip.</param>
        public bool TrySkip(long count)
        {
            if (count < 0 || _data.Length - Position < count)
            {
                return false;
            }

            Position += (int)count;
            return true;
        }

        /// <summary>
        /// Reads a 4-byte little-endian number, or returns false when fewer bytes are left.
        /// </summary>
        /// <param name="value">The number, or 0 when the method returns false.</param>
        public bool TryReadInt32(out int value)
        {
            value = 0;
            if (_data.Length - Position < 4)
            {
                return false;
            }

            value = BinaryPrimitives.ReadInt32LittleEndian(_data.Slice(
                Position,
                4
            ));
            Position += 4;
            return true;
        }

        /// <summary>
        /// Reads a string as BinaryWriter writes it, or returns false when it is cut off or its length is not valid.
        /// </summary>
        /// <param name="value">The text, or null when the method returns false.</param>
        public bool TryReadString(out string value)
        {
            value = null;
            int length = 0;
            for (int shift = 0; shift < 35; shift += 7)
            {
                if (Position >= _data.Length)
                {
                    return false;
                }

                byte part = _data[Position++];
                length |= (part & 0x7F) << shift;
                if ((part & 0x80) == 0)
                {
                    if (length < 0 || _data.Length - Position < length)
                    {
                        return false;
                    }

                    value = Encoding.UTF8.GetString(_data.Slice(
                        Position,
                        length
                    ));
                    Position += length;
                    return true;
                }
            }

            return false;
        }
    }
}
