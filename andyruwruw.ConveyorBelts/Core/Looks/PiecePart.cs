namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// One part of a piece, with a color of its own.
/// </summary>
public sealed class PiecePart
{
    /// <summary>
    /// Its color.
    /// </summary>
    public PartColor Color { get; init; }

    /// <summary>
    /// Its model, in cells.
    /// </summary>
    public MeshData Model { get; init; }
}
