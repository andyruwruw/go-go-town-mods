namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The buildings next to the belts: producers, shops, storage buildings, and construction sites.
/// </summary>
public interface IMachines
{
    /// <summary>
    /// Returns how many items a building would take now.
    /// </summary>
    /// <param name="belt">The cell of the piece that delivers.</param>
    /// <param name="machine">The cell of the building.</param>
    /// <param name="itemName">The item's asset name.</param>
    /// <param name="count">The most items to put in.</param>
    public int RoomFor(
        Cell belt,
        Cell machine,
        string itemName,
        int count
    );

    /// <summary>
    /// Returns how far an item travels from a piece until the building takes it, in cells, or null when there is no
    /// building.
    /// </summary>
    /// <param name="belt">The cell of the piece that delivers.</param>
    /// <param name="machine">The cell of the building.</param>
    public float? WallAt(
        Cell belt,
        Cell machine
    );

    /// <summary>
    /// Puts items into a building and returns how many it took.
    /// </summary>
    /// <param name="belt">The cell of the piece that delivers.</param>
    /// <param name="machine">The cell of the building.</param>
    /// <param name="itemName">The item's asset name.</param>
    /// <param name="count">The most items to put in.</param>
    public int TryInsert(
        Cell belt,
        Cell machine,
        string itemName,
        int count
    );

    /// <summary>
    /// Takes one item out of a building and returns its asset name, or null when there is none.
    /// </summary>
    /// <param name="belt">The cell of the grabber.</param>
    /// <param name="machine">The cell of the building.</param>
    /// <param name="filter">Asset name of the only item to take, or null for any item.</param>
    public string TryTake(
        Cell belt,
        Cell machine,
        string filter
    );
}
