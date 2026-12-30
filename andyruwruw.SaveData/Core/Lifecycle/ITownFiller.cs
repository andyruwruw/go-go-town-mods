namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// Puts what mods keep out of the game's own save back into a town that was just loaded.
///
/// <see cref="SaveLifecycle"/> calls it while it gives mods their data, so all other mods find a complete town.
/// </summary>
internal interface ITownFiller
{
    /// <summary>
    /// Whether a mod adds something to towns. Such a mod gets its data before <see cref="Fill"/>, all others after.
    /// </summary>
    /// <param name="modId">The mod's GUID.</param>
    public bool IsOwner(string modId);

    /// <summary>
    /// Creates what mods added to the town.
    /// </summary>
    public void Fill();
}
