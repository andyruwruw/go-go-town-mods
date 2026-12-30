using GoGoTownMods.SaveData.Core.Serialization;

namespace GoGoTownMods.SaveData;

/// <summary>
/// Hosts mod typed saved data, and handles the save lifecycle, serializer, and logging for it.
///
/// In the game this is <see cref="Core.SaveLifecycle"/>, in the tests a fake.
/// </summary>
internal interface IEntryHost
{
    /// <summary>
    /// The log for mod saved data.
    /// </summary>
    public ISaveDataLog Log { get; }

    /// <summary>
    /// Turns mod typed saved data into JSON and back.
    /// </summary>
    public SaveDataSerializer Serializer { get; }

    /// <summary>
    /// Keeps a copy of saved data a mod could not read. Returns where it went, or null.
    /// </summary>
    /// <param name="entryId">The ID of the mod saved data.</param>
    /// <param name="data">The stored text, unchanged.</param>
    public string KeepUnreadable(
        string entryId,
        string data
    );

    /// <summary>
    /// Has newly opened saved data take part in every save and load.
    /// </summary>
    /// <param name="entry">The mod saved data.</param>
    public void Register(IOpenEntry entry);

    /// <summary>
    /// Leaves saved data out of later saves, because it is being closed.
    /// </summary>
    /// <param name="entry">The mod saved data.</param>
    public void Unregister(IOpenEntry entry);
}
