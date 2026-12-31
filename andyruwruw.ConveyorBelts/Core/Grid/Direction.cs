namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The four directions on the grid, clockwise. Saves contain the names, so never change one.
/// </summary>
public enum Direction
{
    /// <summary>
    /// Towards a higher Y.
    /// </summary>
    North,

    /// <summary>
    /// Towards a higher X.
    /// </summary>
    East,

    /// <summary>
    /// Towards a lower Y.
    /// </summary>
    South,

    /// <summary>
    /// Towards a lower X.
    /// </summary>
    West,
}
