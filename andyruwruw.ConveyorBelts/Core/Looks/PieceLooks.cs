namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The settings that are looks of a piece, so the game's variant control changes them and the game stores them.
/// </summary>
public static class PieceLooks
{
    /// <summary>
    /// How many colors teleporters have. Only ever add colors at the end.
    /// </summary>
    public const int TeleporterColors = 12;

    /// <summary>
    /// The exits of rotating grabbers, in the order of their looks. Towns store the position in this list.
    /// </summary>
    private static readonly Side[] Exits = { Side.Left, Side.Right };

    /// <summary>
    /// Returns the looks of the middle of a piece.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    public static PieceMiddle Middle(BeltKind kind)
    {
        return kind switch
        {
            BeltKind.RotatingGrabber or BeltKind.Sorter => PieceMiddle.Plate,
            BeltKind.RoundRobin or BeltKind.Stacker or BeltKind.Teleporter => PieceMiddle.Round,
            _ => PieceMiddle.Belt,
        };
    }

    /// <summary>
    /// Returns how many looks a piece has.
    /// </summary>
    /// <param name="kind">The piece.</param>
    public static int Count(BeltKind kind)
    {
        return kind switch
        {
            BeltKind.RotatingGrabber => Exits.Length,
            BeltKind.Teleporter => TeleporterColors,
            _ => 1,
        };
    }

    /// <summary>
    /// Returns the look, or the first one if the piece doesn't have it.
    /// </summary>
    /// <param name="kind">The piece.</param>
    /// <param name="look">The number of the look, from 0.</param>
    public static int Clamp(
        BeltKind kind,
        int look
    )
    {
        return look >= 0 && look < Count(kind) ? look : 0;
    }

    /// <summary>
    /// Returns the side a piece with this look delivers to: left or right for rotating grabbers, otherwise the front.
    /// </summary>
    /// <param name="kind">The piece.</param>
    /// <param name="look">The number of the look, from 0.</param>
    public static Side Exit(
        BeltKind kind,
        int look
    )
    {
        return kind == BeltKind.RotatingGrabber ? Exits[Clamp(
            kind,
            look
        )] : Side.Front;
    }
}
