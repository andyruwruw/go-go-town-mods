using System;
using System.IO;

namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// The result of reading a file of mod data: its contents, or whether it was missing, locked, or damaged.
/// </summary>
internal sealed class StoredFile<T>
    where T : class
{
    /// <summary>
    /// Starts out as a missing file; <see cref="Read"/> fills in what it finds.
    /// </summary>
    /// <param name="path">Path of the file.</param>
    private StoredFile(string path)
    {
        Path = path;
    }

    /// <summary>
    /// Reads and parses a file, without throwing for a missing, locked, or damaged one.
    /// </summary>
    /// <param name="path">Path of the file; null or empty counts as missing.</param>
    /// <param name="parse">
    /// Turns the file's bytes into its contents. Returning null or throwing counts as damaged.
    /// </param>
    public static StoredFile<T> Read(
        string path,
        Func<byte[], T> parse
    )
    {
        var file = new StoredFile<T>(path);
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            return file;
        }

        byte[] bytes;
        try
        {
            bytes = SaveFileStore.ReadShared(path);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            file.IsLocked = true;
            return file;
        }

        try
        {
            file.Contents = parse(bytes);
        }
        catch (Exception)
        {
            file.Contents = null;
        }

        file.Damaged = file.Contents == null ? bytes : null;
        return file;
    }

    /// <summary>
    /// Path of the file, also when it is missing.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// The parsed file, or null when it is missing, locked, or damaged.
    /// </summary>
    public T Contents { get; private set; }

    /// <summary>
    /// The raw file when it is damaged or in an unknown format, otherwise null.
    /// </summary>
    public byte[] Damaged { get; private set; }

    /// <summary>
    /// True when the file is there but could not be opened.
    /// </summary>
    public bool IsLocked { get; private set; }
}
