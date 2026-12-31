namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The looks of the middle of a piece.
/// </summary>
public enum PieceMiddle
{
    /// <summary>
    /// The belt runs through.
    /// </summary>
    Belt,

    /// <summary>
    /// A plate that stands still, with a belt on each side that is used.
    /// </summary>
    Plate,

    /// <summary>
    /// A round base without any belt. The belts of its neighbours reach up to it.
    /// </summary>
    Round,
}
