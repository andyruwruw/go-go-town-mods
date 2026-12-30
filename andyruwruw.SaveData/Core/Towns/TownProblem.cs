namespace GoGoTownMods.SaveData.Core.Towns;

/// <summary>
/// The reasons a host can't send its town. The numbers are part of the messages, so they never change.
/// </summary>
internal enum TownProblem
{
    /// <summary>
    /// Nothing is wrong.
    /// </summary>
    None = 0,

    /// <summary>
    /// The host's setting is off, or the guest may not manage the town.
    /// </summary>
    NotAllowed = 1,

    /// <summary>
    /// The town is new and has not been saved yet.
    /// </summary>
    NotSaved = 2,

    /// <summary>
    /// The save could not be read, or the host no longer knows about this import.
    /// </summary>
    Failed = 3,
}
