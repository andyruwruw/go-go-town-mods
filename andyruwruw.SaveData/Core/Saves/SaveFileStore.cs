using System;
using System.IO;

namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// Reads the game's .sav files without blocking the game, and never writes to them.
///
/// It also deletes temp files left by older versions of this mod.
/// </summary>
public static class SaveFileStore
{
    /// <summary>
    /// Ending of the temp files older versions of this mod could leave next to saves.
    /// </summary>
    public const string TempSuffix = ".gtsd.tmp";

    /// <summary>
    /// Number of bytes read first to find a save's header.
    /// </summary>
    private const int HeaderProbeSize = 4096;

    /// <summary>
    /// Most bytes that are read for a save's header.
    /// </summary>
    private const int MaxHeaderSize = 16 * 1024 * 1024;

    /// <summary>
    /// Reads a whole file while the game may still write or delete it, or throws when it can't be opened.
    /// </summary>
    /// <param name="path">Path of the file.</param>
    public static byte[] ReadShared(string path)
    {
        using FileStream stream = OpenShared(path);
        return ReadUpTo(
            stream,
            (int)stream.Length
        );
    }

    /// <summary>
    /// Reads the hash of a save's JSON header from disk, or returns false when the file is missing, busy, or not a
    /// save.
    /// </summary>
    /// <param name="path">Path of the save; null or empty counts as missing.</param>
    /// <param name="headerHash">The hash, or null when the method returns false.</param>
    public static bool TryReadHeaderHash(
        string path,
        out string headerHash
    )
    {
        headerHash = null;
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            return false;
        }

        try
        {
            using FileStream stream = OpenShared(path);
            byte[] prefix = ReadUpTo(
                stream,
                (int)Math.Min(
                    stream.Length,
                    HeaderProbeSize
                )
            );
            if (!SaveFileLayout.TryParseHeader(
                prefix,
                out _,
                out int metaOffset,
                out int metaLength
            ))
            {
                return false;
            }

            long needed = (long)metaOffset + metaLength;
            if (needed > prefix.Length)
            {
                if (needed > stream.Length || needed > MaxHeaderSize)
                {
                    return false;
                }

                stream.Position = 0;
                prefix = ReadUpTo(
                    stream,
                    (int)needed
                );
                if (prefix.Length < needed)
                {
                    return false;
                }
            }

            headerHash = SaveFingerprint.Hash(prefix.AsSpan(
                metaOffset,
                metaLength
            ));
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// Deletes the temp files left by older versions of this mod and returns how many.
    /// </summary>
    /// <param name="savesRoot">The game's Saves folder; its subfolders are searched too.</param>
    public static int DeleteStrayTempFiles(string savesRoot)
    {
        if (!Directory.Exists(savesRoot))
        {
            return 0;
        }

        int deleted = 0;
        foreach (string temp in Directory.EnumerateFiles(
            savesRoot,
            "*" + TempSuffix,
            SearchOption.AllDirectories
        ))
        {
            if (temp.EndsWith(
                TempSuffix,
                StringComparison.OrdinalIgnoreCase
            ) && TryDelete(temp))
            {
                deleted++;
            }
        }

        return deleted;
    }

    /// <summary>
    /// Deletes a file, or returns false when it is busy or access is denied.
    /// </summary>
    /// <param name="path">Path of the file.</param>
    public static bool TryDelete(string path)
    {
        try
        {
            File.Delete(path);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// Opens a file for reading without stopping others from reading, writing, or deleting it.
    /// </summary>
    /// <param name="path">Path of the file.</param>
    private static FileStream OpenShared(string path)
    {
        return new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete
        );
    }

    /// <summary>
    /// Reads bytes from a stream, fewer when it ends early.
    /// </summary>
    /// <param name="stream">Read from its current position.</param>
    /// <param name="count">Most bytes to read.</param>
    private static byte[] ReadUpTo(
        Stream stream,
        int count
    )
    {
        var bytes = new byte[count];
        int offset = 0;
        while (offset < bytes.Length)
        {
            int read = stream.Read(
                bytes,
                offset,
                bytes.Length - offset
            );
            if (read == 0)
            {
                return bytes.AsSpan(
                    0,
                    offset
                ).ToArray();
            }

            offset += read;
        }

        return bytes;
    }
}
