namespace GoGoTownMods.ConveyorBelts.Core.Coop;

/// <summary>
/// A change of one piece that guests can't foresee.
/// </summary>
internal sealed class PieceChange
{
    /// <summary>
    /// The actor ID of the piece.
    /// </summary>
    public int Id { get; init; }

    /// <summary>
    /// True when the piece is gone.
    /// </summary>
    public bool IsGone { get; init; }

    /// <summary>
    /// The new place and settings, or null when they are the same.
    /// </summary>
    public PiecePlace Place { get; init; }

    /// <summary>
    /// The new items, or null when they only moved along.
    /// </summary>
    public PieceLoad Load { get; init; }
}
