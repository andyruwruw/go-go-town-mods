namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// How a piece ends on one of its sides.
/// </summary>
public enum SideEnd
{
    /// <summary>
    /// A rail runs along the side.
    /// </summary>
    Closed,

    /// <summary>
    /// The rail has an opening, because another piece joins here.
    /// </summary>
    Open,

    /// <summary>
    /// The belt loops under, because nothing is there.
    /// </summary>
    Round,

    /// <summary>
    /// The belt runs on into the next piece.
    /// </summary>
    Straight,

    /// <summary>
    /// The belt reaches to the side of the belt in the next cell.
    /// </summary>
    Joined,

    /// <summary>
    /// The belt ends at the round base of the next piece.
    /// </summary>
    Hub,

    /// <summary>
    /// The belt reaches to the wall of a building and has a gate there.
    /// </summary>
    Building,
}
