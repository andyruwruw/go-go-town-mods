namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The items on one piece, whose turn it is on a round robin, and the other end of a teleporter. The game stores
/// everything else about it.
/// </summary>
public sealed class BeltState
{
    /// <summary>
    /// Asset name of the item on the piece, or null.
    /// </summary>
    public string Item { get; set; }

    /// <summary>
    /// How many of the item are on the piece.
    /// </summary>
    public int Count { get; set; }

    /// <summary>
    /// True when the item already came through a teleporter.
    /// </summary>
    public bool Teleported { get; set; }

    /// <summary>
    /// Asset name of the item on its way to a building, or null.
    /// </summary>
    public string Leaving { get; set; }

    /// <summary>
    /// How many of that item are on their way.
    /// </summary>
    public int LeavingCount { get; set; }

    /// <summary>
    /// The direction the building is in.
    /// </summary>
    public Direction LeavingTo { get; set; }

    /// <summary>
    /// Asset name of the item a player laid on top, or null.
    /// </summary>
    public string OnTop { get; set; }

    /// <summary>
    /// The side the last item came from, so that a round robin goes on with the next one. Null for other pieces.
    /// </summary>
    public Direction? LastFedFrom { get; set; }

    /// <summary>
    /// Actor ID of the other end of a teleporter. Null without one, and for other pieces.
    /// </summary>
    public int? Partner { get; set; }
}
