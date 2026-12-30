namespace GoGoTownMods.SaveData;

/// <summary>
/// The kinds of errors that can happen while a mod's saved data is loaded or saved.
/// </summary>
public enum SaveDataProblem
{
    /// <summary>
    /// Loading: the mod's stored data can't be read as its data type. The mod starts with the default, and a copy of
    /// the stored data is kept.
    /// </summary>
    DataUnreadable,

    /// <summary>
    /// Loading: the file with the town's mod data can't be read, so all mods start with the default. A copy of the file
    /// is kept, or nothing is stored for this town, so that no data is overwritten.
    /// </summary>
    FileUnreadable,

    /// <summary>
    /// Loading or saving: one of the mod's own handlers threw. After a Loaded handler, saves keep the stored data
    /// unchanged until the town is loaded again.
    /// </summary>
    HandlerFailed,

    /// <summary>
    /// Saving: the value can't be turned into JSON, so this save keeps the data from the last time it worked.
    /// </summary>
    NotSerializable,

    /// <summary>
    /// Saving: a change could not be taken out of the game's save, or not put back after it.
    /// </summary>
    HoldOutFailed,

    /// <summary>
    /// Saving: the data of all mods could not be written to disk with this save.
    /// </summary>
    FileNotWritten,
}
