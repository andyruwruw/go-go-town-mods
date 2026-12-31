using System;
using System.Collections.Generic;
using System.Linq;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// Moves the items through a network.
///
/// An item crosses one cell at a time and waits in the middle until the next piece or building takes it.
/// </summary>
public sealed class BeltFlow
{
    /// <summary>
    /// How long a piece waits before it asks a building again, in seconds.
    /// </summary>
    public const float RetrySeconds = 0.5f;

    /// <summary>
    /// The pieces that carry the items.
    /// </summary>
    private readonly BeltNetwork _network;

    /// <summary>
    /// How far the items move in the current step.
    /// </summary>
    private readonly KindSteps _cells;

    /// <summary>
    /// The pieces in the order they are updated.
    /// </summary>
    private List<Belt> _order = new();

    /// <summary>
    /// The <see cref="BeltNetwork.Revision"/> that <see cref="_order"/> belongs to.
    /// </summary>
    private int _orderRevision = -1;

    /// <summary>
    /// Creates the flow for a network.
    /// </summary>
    /// <param name="network">The pieces that carry the items.</param>
    /// <param name="speed">
    /// Returns the speed of a kind of piece, as a factor. Null for the same speed everywhere.
    /// </param>
    public BeltFlow(
        BeltNetwork network,
        Func<BeltKind, float> speed = null
    )
    {
        _network = network;
        _cells = new KindSteps(speed);
    }

    /// <summary>
    /// Returns true when grabbers may take the item of a piece. On a teleporter, one that has yet to go to the other
    /// end stays.
    /// </summary>
    /// <param name="source">The piece.</param>
    private static bool IsFreeToGrab(Belt source)
    {
        return source.Partner == null || source.Item.Teleported;
    }

    /// <summary>
    /// Moves a piece's items along and shortens its waiting times.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="cells">How many cells the items move.</param>
    /// <param name="seconds">How much time has passed.</param>
    private static void Advance(
        Belt belt,
        float cells,
        float seconds
    )
    {
        belt.TakeRetry = Math.Max(
            0f,
            belt.TakeRetry - seconds
        );
        belt.DeliverRetry = Math.Max(
            0f,
            belt.DeliverRetry - seconds
        );
        for (int i = 0; i < belt.InsertRetry.Length; i++)
        {
            belt.InsertRetry[i] = Math.Max(
                0f,
                belt.InsertRetry[i] - seconds
            );
        }

        belt.MoveItems(cells);
    }

    /// <summary>
    /// Puts an item on the teleporter it comes out of.
    /// </summary>
    /// <param name="teleporter">The teleporter.</param>
    /// <param name="item">The item.</param>
    private static void Materialize(
        Belt teleporter,
        BeltItem item
    )
    {
        item.Teleported = true;
        item.Heading = teleporter.Facing;
        teleporter.Item = item;
        teleporter.ResetRetries();
    }

    /// <summary>
    /// Hands an item that has come to a building's wall to the building. What doesn't fit any more waits there.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="machines">The buildings next to the belts.</param>
    private static void Deliver(
        Belt belt,
        IMachines machines
    )
    {
        BeltItem item = belt.Leaving;
        if (item?.IsAtWall != true || belt.DeliverRetry > 0f)
        {
            return;
        }

        int taken = Math.Clamp(
            machines.TryInsert(
                belt.Cell,
                belt.Cell.Step(item.Heading),
                item.Name,
                item.Count
            ),
            0,
            item.Count
        );
        if (taken == item.Count)
        {
            item.Deliver();
            return;
        }

        item.Count -= taken;
        belt.DeliverRetry = RetrySeconds;
    }

    /// <summary>
    /// Lets the item a player laid on top go in when there is room, or adds it to the stack in a stacker.
    /// </summary>
    /// <param name="belt">The piece.</param>
    private static void TakeFromTop(Belt belt)
    {
        BeltItem item = belt.OnTop;
        if (item?.HasArrived != true)
        {
            return;
        }

        if (belt.Item == null)
        {
            belt.OnTop = null;
            belt.Item = item;
            item.Heading = belt.Facing;
            belt.ResetRetries();
        }
        else if (belt.Kind == BeltKind.Stacker && Room(
            belt,
            item.Name
        ) > 0)
        {
            belt.OnTop = null;
            belt.Item.Count++;
        }
    }

    /// <summary>
    /// Moves items from one piece to the next.
    /// </summary>
    /// <param name="source">The piece they leave.</param>
    /// <param name="target">The piece they go to.</param>
    /// <param name="side">The side of the target they enter through.</param>
    /// <param name="count">How many items to move.</param>
    private static void Move(
        Belt source,
        Belt target,
        Direction side,
        int count
    )
    {
        source.LastFedTo = side.Opposite();
        BeltItem item = Detach(
            source,
            count
        );
        if (target.Item == null)
        {
            Receive(
                target,
                item,
                side
            );
            return;
        }

        item.Depart(side.Opposite());
        target.Item.Count += count;
        target.Joining = item;
        target.LastFedFrom = side;
    }

    /// <summary>
    /// Takes items off a piece and returns them.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="count">How many items to take.</param>
    private static BeltItem Detach(
        Belt belt,
        int count
    )
    {
        BeltItem item = belt.Item;
        if (count < item.Count)
        {
            return item.Split(count);
        }

        belt.Item = null;
        belt.TakeRetry = 0f;
        item.Below = 0;
        return item;
    }

    /// <summary>
    /// Puts an item on an empty piece.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="item">The item.</param>
    /// <param name="side">The side it enters through.</param>
    private static void Receive(
        Belt belt,
        BeltItem item,
        Direction side
    )
    {
        item.Depart(side.Opposite());
        belt.Item = item;
        belt.LastFedFrom = side;
        belt.ResetRetries();
    }

    /// <summary>
    /// Returns true when a piece may send its item out through a side.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="direction">The side.</param>
    private static bool LeavesBy(
        Belt belt,
        Direction direction
    )
    {
        return BeltShape.Exits(
            belt,
            direction
        ) && belt.Kind switch
        {
            BeltKind.Sorter => belt.SortsTo(
                (Side)direction.TurnsFrom(belt.Facing),
                belt.Item.Name
            ),
            _ => true,
        };
    }

    /// <summary>
    /// Returns how many items leave a piece at once.
    /// </summary>
    /// <param name="belt">The piece.</param>
    private static int Portion(Belt belt)
    {
        return belt.Kind is BeltKind.Stacker or BeltKind.Splitter ? Math.Min(
            belt.Amount,
            belt.Item.Count
        ) : belt.Item.Count;
    }

    /// <summary>
    /// Returns how many of an item fit on a piece now.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="itemName">The item's asset name.</param>
    private static int Room(
        Belt belt,
        string itemName
    )
    {
        if (belt.Joining != null || !belt.Handles(itemName) || (belt.Item == null && belt.OnTop != null))
        {
            return 0;
        }

        if (belt.Kind == BeltKind.Stacker)
        {
            return belt.Item == null ? belt.Amount : belt.Item.Name == itemName ? Math.Max(
                0,
                belt.Amount - belt.Item.Count
            ) : 0;
        }

        return belt.Item == null ? int.MaxValue : 0;
    }

    /// <summary>
    /// Moves all items one step further.
    /// </summary>
    /// <param name="cells">How many cells a piece at normal speed moves its item.</param>
    /// <param name="seconds">How much time has passed.</param>
    /// <param name="machines">The buildings next to the belts.</param>
    public void Step(
        float cells,
        float seconds,
        IMachines machines
    )
    {
        if (_orderRevision != _network.Revision)
        {
            _order = BeltOrder.Sort(_network);
            _orderRevision = _network.Revision;
        }

        _cells.Start(cells);
        foreach (Belt belt in _order)
        {
            Advance(
                belt,
                _cells.On(belt),
                seconds
            );
        }

        foreach (Belt belt in _order)
        {
            TakeBack(
                belt,
                machines
            );
            Teleport(belt);
            SendToMachine(
                belt,
                machines
            );
            Deliver(
                belt,
                machines
            );
            Fill(
                belt,
                machines
            );
        }
    }

    /// <summary>
    /// Returns true when a grabber next to a teleporter takes an item from it.
    /// </summary>
    /// <param name="teleporter">The teleporter.</param>
    /// <param name="itemName">The item's asset name.</param>
    private bool IsGrabbed(
        Belt teleporter,
        string itemName
    )
    {
        return _network.Around(teleporter).Any(neighbour => BeltShape.Pulls(
            neighbour.Belt,
            teleporter
        ) && neighbour.Belt.Handles(itemName));
    }

    /// <summary>
    /// Returns true when a belt leads onto a teleporter, or a player has laid an item on top.
    /// </summary>
    /// <param name="teleporter">The teleporter.</param>
    private bool IsFed(Belt teleporter)
    {
        return teleporter.OnTop != null || _network.Around(teleporter).Any(neighbour => BeltShape.Pushes(
            neighbour.Belt,
            neighbour.Side.Opposite(),
            teleporter
        ));
    }

    /// <summary>
    /// Returns true when a teleporter holds an item for the other end.
    ///
    /// Once the pieces around a pair are turned around, that is also true for an item that came out before. No grabber
    /// takes it off here any more, so it would block everything that comes in now. It goes back to where one does.
    /// </summary>
    /// <param name="teleporter">A teleporter with another end.</param>
    private bool IsWaitingToTeleport(Belt teleporter)
    {
        BeltItem item = teleporter.Item;
        return item is { HasArrived: true } && (!item.Teleported || (IsFed(teleporter) && !IsGrabbed(
            teleporter,
            item.Name
        ) && IsGrabbed(
            teleporter.Partner,
            item.Name
        )));
    }

    /// <summary>
    /// Sends an item to the other end of a teleporter once that end is free. Two ends with an item for each other swap
    /// them.
    /// </summary>
    /// <param name="belt">The piece the item is on.</param>
    private void Teleport(Belt belt)
    {
        Belt partner = belt.Partner;
        if (partner == null || !IsWaitingToTeleport(belt))
        {
            return;
        }

        if (partner.Item == null ? partner.OnTop != null : !IsWaitingToTeleport(partner))
        {
            return;
        }

        BeltItem leaving = belt.Item;
        belt.Item = null;
        if (partner.Item != null)
        {
            Materialize(
                belt,
                partner.Item
            );
        }

        Materialize(
            partner,
            leaving
        );
        belt.Teleports++;
        partner.Teleports++;
    }

    /// <summary>
    /// Puts an item that was on its way to a building back on its piece, once the building is not there any more or the
    /// piece points elsewhere.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="machines">The buildings next to the belts.</param>
    private void TakeBack(
        Belt belt,
        IMachines machines
    )
    {
        BeltItem item = belt.Leaving;
        if (item?.IsUndelivered != true)
        {
            return;
        }

        Cell cell = belt.Cell.Step(item.Heading);
        if (BeltShape.Exits(
            belt,
            item.Heading
        ) && _network.At(cell) == null && machines.WallAt(
            belt.Cell,
            cell
        ) != null)
        {
            return;
        }

        if (belt.Item == null)
        {
            item.Return();
            belt.Item = item;
            belt.Leaving = null;
        }
        else if (belt.Item.Name == item.Name)
        {
            belt.Item.Count += item.Count;
            belt.Leaving = null;
        }
    }

    /// <summary>
    /// Sends a piece's item on to the building it is headed for.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="machines">The buildings next to the belts.</param>
    private void SendToMachine(
        Belt belt,
        IMachines machines
    )
    {
        if (belt.Leaving != null || NextExit(belt) is not Direction direction)
        {
            return;
        }

        Cell cell = belt.Cell.Step(direction);
        if (_network.At(cell) != null)
        {
            return;
        }

        // Null for a building that was just built too. Nobody has looked at it yet, so the item would come right back.
        float? wall = machines.WallAt(
            belt.Cell,
            cell
        );
        int offered = Portion(belt);
        int wanted = wall == null ? 0 : Math.Clamp(
            machines.RoomFor(
                belt.Cell,
                cell,
                belt.Item.Name,
                offered
            ),
            0,
            offered
        );
        if (wanted < offered)
        {
            belt.InsertRetry[(int)direction] = RetrySeconds;
        }

        if (wanted > 0)
        {
            belt.LastFedTo = direction;
            belt.Leaving = Detach(
                belt,
                wanted
            );
            belt.Leaving.DepartToBuilding(
                direction,
                wall.Value
            );
            belt.DeliverRetry = 0f;
        }
    }

    /// <summary>
    /// Gives a piece with room its next item, from another piece or, for a grabber, from the building behind it.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="machines">The buildings next to the belts.</param>
    private void Fill(
        Belt belt,
        IMachines machines
    )
    {
        TakeFromTop(belt);
        bool isFull = belt.Item == null ? belt.OnTop != null : belt.Kind != BeltKind.Stacker;
        if (isFull || TakeFromNeighbour(belt))
        {
            return;
        }

        if (!belt.IsGrabber || belt.TakeRetry > 0f || _network.At(belt.Back) != null)
        {
            return;
        }

        string taken = machines.TryTake(
            belt.Cell,
            belt.Back,
            belt.Filter()
        );
        if (taken == null)
        {
            belt.TakeRetry = RetrySeconds;
            return;
        }

        Receive(
            belt,
            new BeltItem(
                taken,
                1,
                belt.Facing,
                0f
            ),
            belt.Facing.Opposite()
        );
    }

    /// <summary>
    /// Takes items from a piece next to this one, or returns false when none has any for it.
    /// </summary>
    /// <param name="belt">The piece that gets them.</param>
    private bool TakeFromNeighbour(Belt belt)
    {
        for (int turn = 1; turn <= DirectionMath.Count; turn++)
        {
            Direction side = belt.LastFedFrom.Turn(turn);
            Belt source = _network.At(belt.Cell.Step(side));
            if (source?.Item == null
                || !source.Item.HasArrived
                || !(NextExit(source) == side.Opposite() || (IsFreeToGrab(source) && BeltShape.Pulls(
                    belt,
                    source
                ))))
            {
                continue;
            }

            int count = Math.Min(
                Portion(source),
                Room(
                    belt,
                    source.Item.Name
                )
            );
            if (count > 0)
            {
                Move(
                    source,
                    belt,
                    side,
                    count
                );
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Returns the side a piece's item leaves by next, or null while it has to wait. Open sides take turns.
    /// </summary>
    /// <param name="belt">The piece.</param>
    private Direction? NextExit(Belt belt)
    {
        if (belt.Item == null || !belt.Item.HasArrived || !IsReady(belt))
        {
            return null;
        }

        for (int turn = 1; turn <= DirectionMath.Count; turn++)
        {
            Direction direction = belt.LastFedTo.Turn(turn);
            if (!LeavesBy(
                belt,
                direction
            ))
            {
                continue;
            }

            Belt target = _network.At(belt.Cell.Step(direction));
            bool isOpen = target == null
                ? belt.InsertRetry[(int)direction] <= 0f
                : BeltShape.Enters(
                    target,
                    direction.Opposite()
                ) && (target.Kind != BeltKind.RoundRobin || _network.NextFeeder(target) == direction.Opposite()) && Room(
                    target,
                    belt.Item.Name
                ) > 0;
            if (isOpen)
            {
                return direction;
            }
        }

        return null;
    }

    /// <summary>
    /// Returns true when a piece can hand its item on. A stacker waits for a full stack, or for a different item to
    /// queue up.
    /// </summary>
    /// <param name="belt">The piece.</param>
    private bool IsReady(Belt belt)
    {
        return belt.Kind != BeltKind.Stacker
            || (belt.Joining == null && (belt.Item.Count >= belt.Amount || IsOtherItemWaiting(belt)));
    }

    /// <summary>
    /// Returns true when an item that doesn't fit on the stack waits to enter a stacker.
    /// </summary>
    /// <param name="stacker">The stacker.</param>
    private bool IsOtherItemWaiting(Belt stacker)
    {
        if (stacker.OnTop != null && stacker.OnTop.Name != stacker.Item.Name)
        {
            return true;
        }

        for (int i = 0; i < DirectionMath.Count; i++)
        {
            Direction side = (Direction)i;
            Belt source = _network.At(stacker.Cell.Step(side));
            if (source?.Item != null
                && source.Item.HasArrived
                && source.Item.Name != stacker.Item.Name
                && (source.Kind != BeltKind.Stacker || source.Item.Count >= source.Amount)
                && BeltShape.Enters(
                    stacker,
                    side
                )
                && LeavesBy(
                    source,
                    side.Opposite()
                ))
            {
                return true;
            }
        }

        return false;
    }
}
