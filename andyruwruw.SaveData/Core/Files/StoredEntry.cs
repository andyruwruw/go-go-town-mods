namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// One mod's saved data as text, with the version of the mod that wrote it.
/// </summary>
public sealed class StoredEntry
{
    /// <summary>
    /// Pairs the data with the mod version that wrote it.
    /// </summary>
    /// <param name="data">The data as text.</param>
    /// <param name="modVersion">Version of the mod that wrote it, or null when it is not known.</param>
    public StoredEntry(
        string data,
        string modVersion
    )
    {
        Data = data;
        ModVersion = modVersion;
    }

    /// <summary>
    /// The data as text: JSON for typed saved data, otherwise whatever the mod returned.
    /// </summary>
    public string Data { get; }

    /// <summary>
    /// Version of the mod that wrote the data, or null when it is not known.
    /// </summary>
    public string ModVersion { get; }
}
