namespace GoGoTownMods.SaveData.Core.Towns;

/// <summary>
/// Adds a town to the game's towns on this machine, for <see cref="TownImport"/>.
///
/// In the game this is GameTowns, in the tests a fake.
/// </summary>
internal interface ITownStore
{
    /// <summary>
    /// False when the game already has as many towns as it allows.
    /// </summary>
    public bool HasRoom { get; }

    /// <summary>
    /// Saves a town as a new one and returns its folder's name. Throws when it can't be written.
    /// </summary>
    /// <param name="town">The town the host sent.</param>
    /// <param name="isListed">False when the game only notices the town after a restart.</param>
    public string Add(
        TownPackage town,
        out bool isListed
    );
}
