using System;
using System.Collections.Generic;
using System.Linq;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// A placed piece, which holds one item or one stack.
/// </summary>
public sealed class Belt
{
    /// <summary>
    /// Creates a piece with nothing on it.
    /// </summary>
    /// <param name="id">Its actor ID.</param>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="cell">The cell it stands in.</param>
    /// <param name="facing">The direction it points.</param>
    /// <param name="setup">What is set on it.</param>
    internal Belt(
        int id,
        BeltKind kind,
        Cell cell,
        Direction facing,
        PieceSetup setup
    )
    {
        Id = id;
        Kind = kind;
        Cell = cell;
        Facing = facing;
        Setup = setup;
        LastFedFrom = facing;
        LastFedTo = facing.Opposite();
    }

    /// <summary>
    /// Moves an item along and returns it, or returns null once it has arrived.
    /// </summary>
    /// <param name="item">The item, or null.</param>
    /// <param name="cells">How many cells it moves.</param>
    private static BeltItem StillMoving(
        BeltItem item,
        float cells
    )
    {
        item?.Advance(cells);
        return item is { HasArrived: true, IsUndelivered: false } ? null : item;
    }

    /// <summary>
    /// Its actor ID.
    /// </summary>
    public int Id { get; internal set; }

    /// <summary>
    /// The kind of piece.
    /// </summary>
    public BeltKind Kind { get; }

    /// <summary>
    /// The cell it stands in.
    /// </summary>
    public Cell Cell { get; private set; }

    /// <summary>
    /// The direction it points.
    /// </summary>
    public Direction Facing { get; private set; }

    /// <summary>
    /// The item or stack on it.
    /// </summary>
    public BeltItem Item { get; internal set; }

    /// <summary>
    /// The item that is sliding into a building. The building gets it at its wall; after that it is only there to be
    /// drawn, see <see cref="BeltItem.IsUndelivered"/>.
    /// </summary>
    public BeltItem Leaving { get; internal set; }

    /// <summary>
    /// The item that is still moving onto the stack. Only for drawing: <see cref="Item"/> already counts it.
    /// </summary>
    public BeltItem Joining { get; internal set; }

    /// <summary>
    /// The item a player laid on top of a piece that was not empty. It goes in as soon as there is room, before any
    /// other. <see cref="BeltItem.Travel"/> only tells when it has landed.
    /// </summary>
    public BeltItem OnTop { get; internal set; }

    /// <summary>
    /// Its settings.
    /// </summary>
    public PieceSetup Setup { get; private set; }

    /// <summary>
    /// The other end of a teleporter, or null while there is none for it.
    /// </summary>
    public Belt Partner { get; internal set; }

    /// <summary>
    /// How often items have appeared on a teleporter or vanished from it, since the town was loaded. Only for drawing.
    /// </summary>
    public int Teleports { get; internal set; }

    /// <summary>
    /// Number of items a stacker collects, or a splitter hands on at a time.
    /// </summary>
    public int Amount => Setup.Amount;

    /// <summary>
    /// True for all three kinds of grabber.
    /// </summary>
    public bool IsGrabber => Kind is BeltKind.Grabber or BeltKind.RotatingGrabber or BeltKind.SmartGrabber;

    /// <summary>
    /// The side a rotating grabber delivers to, left or right. Front for every other piece.
    /// </summary>
    public Side Exit => PieceLooks.Exit(
        Kind,
        Setup.Look
    );

    /// <summary>
    /// The cell behind it.
    /// </summary>
    public Cell Back => Cell.Step(Facing.Opposite());

    /// <summary>
    /// Returns the item set for a side of a sorter or for a smart grabber, or null for any item.
    /// </summary>
    /// <param name="side">The side of a sorter. A smart grabber only uses the front.</param>
    public string Filter(Side side = Side.Front)
    {
        return Setup.ItemFor(side);
    }

    /// <summary>
    /// Returns true when the piece accepts an item from a belt. A player can put anything anywhere.
    /// </summary>
    /// <param name="itemName">The item's asset name.</param>
    public bool Handles(string itemName)
    {
        return Kind switch
        {
            BeltKind.SmartGrabber => Filter() == null || Filter() == itemName,
            BeltKind.Sorter => SortsTo(
                Side.Front,
                itemName
            ) || SortsTo(
                Side.Left,
                itemName
            ) || SortsTo(
                Side.Right,
                itemName
            ),
            BeltKind.Teleporter => Partner != null,
            _ => true,
        };
    }

    /// <summary>
    /// The actor ID of a teleporter that was its other end when the town was saved, and that is still being loaded. No
    /// other one can be its partner until then.
    /// </summary>
    internal int? AwaitedPartner { get; set; }

    /// <summary>
    /// The side the last item came from. Sides take turns, starting after this one.
    /// </summary>
    internal Direction LastFedFrom { get; set; }

    /// <summary>
    /// The side the last item left by. Sides take turns, starting after this one.
    /// </summary>
    internal Direction LastFedTo { get; set; }

    /// <summary>
    /// Seconds until the building on each side is asked again, by <see cref="Direction"/>.
    /// </summary>
    internal float[] InsertRetry { get; } = new float[DirectionMath.Count];

    /// <summary>
    /// Seconds until a grabber asks the building behind it again.
    /// </summary>
    internal float TakeRetry { get; set; }

    /// <summary>
    /// Time until <see cref="Leaving"/> is offered to its building again, in seconds.
    /// </summary>
    internal float DeliverRetry { get; set; }

    /// <summary>
    /// All items on it, also those that are only there to be drawn.
    /// </summary>
    internal IEnumerable<BeltItem> Items => new[] { Item, Joining, Leaving, OnTop }.Where(item => item != null);

    /// <summary>
    /// Returns true when a sorter sends an item to a side. Sides with nothing set get the items that no side is set to.
    /// </summary>
    /// <param name="side">The side of the sorter.</param>
    /// <param name="itemName">The item's asset name.</param>
    internal bool SortsTo(
        Side side,
        string itemName
    )
    {
        return Filter(side) == itemName || (Filter(side) == null && !Setup.Items.Values.Contains(itemName));
    }

    /// <summary>
    /// Updates the piece to what the game has now. The item stays on it.
    /// </summary>
    /// <param name="cell">The cell it stands in.</param>
    /// <param name="facing">The direction it points.</param>
    /// <param name="setup">What is set on it.</param>
    internal void Update(
        Cell cell,
        Direction facing,
        PieceSetup setup
    )
    {
        if (cell != Cell)
        {
            Leaving = Leaving?.IsUndelivered == true ? Leaving : null;
            Joining = null;
        }

        Cell = cell;
        Facing = facing;
        Setup = setup;
        ResetRetries();
    }

    /// <summary>
    /// Moves its items along.
    /// </summary>
    /// <param name="cells">How many cells they move.</param>
    internal void MoveItems(float cells)
    {
        Item?.Advance(cells);
        OnTop?.Advance(cells);
        Leaving = StillMoving(
            Leaving,
            cells
        );
        Joining = StillMoving(
            Joining,
            cells
        );
    }

    /// <summary>
    /// Lets the piece ask the buildings next to it again right away.
    /// </summary>
    internal void ResetRetries()
    {
        Array.Clear(
            InsertRetry,
            0,
            InsertRetry.Length
        );
        TakeRetry = 0f;
        DeliverRetry = 0f;
    }
}
