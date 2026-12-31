namespace GoGoTownMods.ConveyorBelts.Core.Coop;

/// <summary>
/// The items on a piece at one moment and everything else that changes while the belts run, as the host describes it to
/// guests.
/// </summary>
internal sealed class PieceLoad
{
    /// <summary>
    /// The item on the piece, or null.
    /// </summary>
    public ItemState Item { get; init; }

    /// <summary>
    /// The item that is moving onto the stack, or null.
    /// </summary>
    public ItemState Joining { get; init; }

    /// <summary>
    /// The item that is sliding into a building, or null.
    /// </summary>
    public ItemState Leaving { get; init; }

    /// <summary>
    /// The item a player laid on top, or null.
    /// </summary>
    public ItemState OnTop { get; init; }

    /// <summary>
    /// The side the last item came from, which decides whose turn it is on a round robin.
    /// </summary>
    public Direction LastFedFrom { get; init; }

    /// <summary>
    /// The actor ID of the other end of a teleporter, or null.
    /// </summary>
    public int? Partner { get; init; }

    /// <summary>
    /// How often items have appeared on a teleporter or vanished from it.
    /// </summary>
    public int Teleports { get; init; }
}
