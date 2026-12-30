namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// The location of one save on disk: its town, file name, and full path.
/// </summary>
internal sealed class SaveLocation
{
    /// <summary>
    /// Describes one save without checking that it exists.
    /// </summary>
    /// <param name="fileName">The save's file name, as the game gives it.</param>
    /// <param name="town">The town's folder name, or empty when it is not known.</param>
    /// <param name="savePath">Full path of the save, or null when it is not known.</param>
    public SaveLocation(
        string fileName,
        string town,
        string savePath
    )
    {
        FileName = fileName;
        Town = town;
        SavePath = savePath;
    }

    /// <summary>
    /// The save's file name, as the game gives it.
    /// </summary>
    public string FileName { get; }

    /// <summary>
    /// The town's folder name, or empty when it is not known.
    /// </summary>
    public string Town { get; }

    /// <summary>
    /// Full path of the save, or null when it is not known.
    /// </summary>
    public string SavePath { get; }

    /// <summary>
    /// Full path of the save's companion file, or null when <see cref="SavePath"/> is null.
    /// </summary>
    public string CompanionPath => SavePath == null ? null : CompanionStore.PathFor(SavePath);
}
