namespace GoGoTownMods.ConveyorBelts.Core.Coop;

/// <summary>
/// The place and the settings of a piece, as the host describes them to guests.
/// </summary>
internal sealed class PiecePlace
{
    /// <summary>
    /// Describes a piece.
    /// </summary>
    /// <param name="belt">The piece.</param>
    public static PiecePlace Of(Belt belt)
    {
        return new PiecePlace
        {
            Kind = belt.Kind,
            Cell = belt.Cell,
            Facing = belt.Facing,
            Setup = belt.Setup,
        };
    }

    /// <summary>
    /// The kind of piece.
    /// </summary>
    public BeltKind Kind { get; init; }

    /// <summary>
    /// The cell it stands in.
    /// </summary>
    public Cell Cell { get; init; }

    /// <summary>
    /// The direction it points.
    /// </summary>
    public Direction Facing { get; init; }

    /// <summary>
    /// Its settings.
    /// </summary>
    public PieceSetup Setup { get; init; }
}
