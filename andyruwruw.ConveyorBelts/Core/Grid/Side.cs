namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The sides of a piece that items can leave by. The value is the number of quarter turns clockwise from the front.
///
/// Towns store the values in <see cref="ItemSlots.IdOf"/>, so never change one.
/// </summary>
public enum Side
{
    /// <summary>
    /// The side the piece points to.
    /// </summary>
    Front = 0,

    /// <summary>
    /// The right side, seen in the direction the piece points.
    /// </summary>
    Right = 1,

    /// <summary>
    /// The left side, seen in the direction the piece points.
    /// </summary>
    Left = 3,
}
