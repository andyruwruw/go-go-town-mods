using System.Collections.Generic;
using System.Linq;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// All placed pieces, by actor ID and by cell. <see cref="BeltFlow"/> moves the items on them.
/// </summary>
public sealed class BeltNetwork
{
    /// <summary>
    /// An item laid on top starts with this much of its way behind it, so that it lands before it goes in.
    /// </summary>
    private const float LandingTravel = 0.5f;

    /// <summary>
    /// All pieces by their actor ID.
    /// </summary>
    private readonly Dictionary<int, Belt> _byId = new();

    /// <summary>
    /// The piece of each cell.
    /// </summary>
    private readonly Dictionary<Cell, Belt> _byCell = new();

    /// <summary>
    /// The pieces in <see cref="_byCell"/>, in the order they came.
    /// </summary>
    private readonly List<Belt> _belts = new();

    /// <summary>
    /// Saved items of pieces that are not in the town now, by actor ID. They go back into every save.
    /// </summary>
    private Dictionary<int, BeltState> _waiting = new();

    /// <summary>
    /// Returns true when a player can put an item on a piece: on every one, but only one can wait on top.
    /// </summary>
    /// <param name="belt">The piece.</param>
    public static bool CanPlace(Belt belt)
    {
        return belt.OnTop == null;
    }

    /// <summary>
    /// Puts one item in the middle of a piece and returns it, or returns null when one is waiting there already. While
    /// the piece carries something else, the item waits on top.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="itemName">The item.</param>
    public static BeltItem Place(
        Belt belt,
        string itemName
    )
    {
        if (!CanPlace(belt))
        {
            return null;
        }

        var item = new BeltItem(
            itemName,
            1,
            belt.Facing,
            belt.Item == null ? 1f : LandingTravel
        );
        if (belt.Item == null)
        {
            belt.Item = item;
        }
        else
        {
            belt.OnTop = item;
        }

        belt.ResetRetries();
        return item;
    }

    /// <summary>
    /// Returns the items on a piece from the top down, without one that a building already has.
    /// </summary>
    /// <param name="belt">The piece.</param>
    public static IEnumerable<BeltItem> CarriedBy(Belt belt)
    {
        if (belt.OnTop != null)
        {
            yield return belt.OnTop;
        }

        if (belt.Item != null)
        {
            yield return belt.Item;
        }

        if (belt.Leaving?.IsUndelivered == true)
        {
            yield return belt.Leaving;
        }
    }

    /// <summary>
    /// Makes a teleporter the other end of another one, and frees the ones they had before.
    /// </summary>
    /// <param name="teleporter">The teleporter.</param>
    /// <param name="partner">Its new other end, or null for none.</param>
    internal static void Pair(
        Belt teleporter,
        Belt partner
    )
    {
        Unlink(teleporter);
        if (partner != null && partner != teleporter)
        {
            Unlink(partner);
            Link(
                teleporter,
                partner
            );
        }
    }

    /// <summary>
    /// Gives a new piece its item back.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="state">Its saved state.</param>
    private static void Restore(
        Belt belt,
        BeltState state
    )
    {
        if (state.Item != null && state.Count > 0)
        {
            belt.Item = new BeltItem(
                state.Item,
                state.Count,
                belt.Facing,
                1f
            )
            {
                Teleported = state.Teleported,
            };
        }

        if (state.Leaving != null && state.LeavingCount > 0)
        {
            belt.Leaving = new BeltItem(
                state.Leaving,
                state.LeavingCount,
                state.LeavingTo,
                0f
            );
            belt.Leaving.DepartToBuilding(
                state.LeavingTo,
                BeltSizes.StraightReach
            );
        }

        if (state.OnTop != null)
        {
            belt.OnTop = new BeltItem(
                state.OnTop,
                1,
                belt.Facing,
                1f
            );
        }

        belt.LastFedFrom = state.LastFedFrom ?? belt.LastFedFrom;
        belt.AwaitedPartner = state.Partner;
    }

    /// <summary>
    /// Takes an item with all it counts off a piece.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="item">One of <see cref="CarriedBy"/>.</param>
    private static void Remove(
        Belt belt,
        BeltItem item
    )
    {
        if (item == belt.OnTop)
        {
            belt.OnTop = null;
        }
        else if (item == belt.Item)
        {
            belt.Item = null;
            belt.Joining = null;
        }
        else
        {
            belt.Leaving = null;
        }
    }

    /// <summary>
    /// Makes two teleporters the ends of a pair.
    /// </summary>
    /// <param name="first">One of them.</param>
    /// <param name="second">The other one.</param>
    private static void Link(
        Belt first,
        Belt second
    )
    {
        first.Partner = second;
        second.Partner = first;
        first.AwaitedPartner = null;
        second.AwaitedPartner = null;
    }

    /// <summary>
    /// Frees a teleporter and its other end.
    /// </summary>
    /// <param name="teleporter">The teleporter.</param>
    private static void Unlink(Belt teleporter)
    {
        if (teleporter.Partner != null)
        {
            teleporter.Partner.Partner = null;
            teleporter.Partner = null;
        }
    }

    /// <summary>
    /// True when it shows the belts of another computer. It makes no pairs of teleporters by itself then.
    /// </summary>
    public bool IsCopy { get; set; }

    /// <summary>
    /// Number that goes up whenever a piece is added, changed, or removed.
    /// </summary>
    public int Revision { get; private set; }

    /// <summary>
    /// All pieces, never two in one cell. While pieces are moved, two can share a cell for a moment. Only the one that
    /// was there first counts then.
    /// </summary>
    public IReadOnlyList<Belt> Belts => _belts;

    /// <summary>
    /// Returns the piece in a cell, or null when there is none.
    /// </summary>
    /// <param name="cell">The cell.</param>
    public Belt At(Cell cell)
    {
        return _byCell.TryGetValue(
            cell,
            out Belt belt
        ) ? belt : null;
    }

    /// <summary>
    /// Returns the piece with an actor ID, or null when there is none.
    /// </summary>
    /// <param name="id">The actor ID.</param>
    public Belt Find(int id)
    {
        return _byId.TryGetValue(
            id,
            out Belt belt
        ) ? belt : null;
    }

    /// <summary>
    /// Adds a piece with its saved item, or updates the one with this actor ID, and returns it.
    /// </summary>
    /// <param name="id">The actor ID.</param>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="cell">The cell it stands in.</param>
    /// <param name="facing">The direction it points.</param>
    /// <param name="setup">What is set on it, or null for nothing.</param>
    public Belt Put(
        int id,
        BeltKind kind,
        Cell cell,
        Direction facing,
        PieceSetup setup = null
    )
    {
        setup ??= PieceSetup.Plain;
        Belt belt = Find(id);
        if (belt == null)
        {
            belt = new Belt(
                id,
                kind,
                cell,
                facing,
                setup
            );
            _byId.Add(
                id,
                belt
            );
            if (_waiting.Remove(
                id,
                out BeltState state
            ))
            {
                Restore(
                    belt,
                    state
                );
            }

            Enter(belt);
        }
        else if (belt.Cell != cell)
        {
            Leave(belt);
            belt.Update(
                cell,
                facing,
                setup
            );
            Enter(belt);
        }
        else if (belt.Facing != facing || !belt.Setup.IsSameAs(setup))
        {
            belt.Update(
                cell,
                facing,
                setup
            );
        }
        else
        {
            return belt;
        }

        if (kind == BeltKind.Teleporter)
        {
            LinkTeleporters();
        }

        Revision++;
        return belt;
    }

    /// <summary>
    /// Removes a deleted piece with its saved state and returns it with its item, or returns null when there is none.
    /// </summary>
    /// <param name="id">The actor ID.</param>
    public Belt Remove(int id)
    {
        bool wasWaiting = _waiting.Remove(id);
        if (!_byId.Remove(
            id,
            out Belt belt
        ))
        {
            if (wasWaiting)
            {
                LinkTeleporters();
            }

            return null;
        }

        Leave(belt);
        Unlink(belt);
        LinkTeleporters();
        Revision++;
        return belt;
    }

    /// <summary>
    /// Gives a piece, or the saved state of one, the new actor ID it got from the game.
    /// </summary>
    /// <param name="before">The old actor ID.</param>
    /// <param name="after">The new actor ID.</param>
    public void ChangeId(
        int before,
        int after
    )
    {
        if (_waiting.Remove(
            before,
            out BeltState state
        ))
        {
            _waiting[after] = state;
        }

        foreach (BeltState other in _waiting.Values.Where(other => other.Partner == before))
        {
            other.Partner = after;
        }

        foreach (Belt other in _byId.Values.Where(other => other.AwaitedPartner == before))
        {
            other.AwaitedPartner = after;
        }

        if (_byId.Remove(
            before,
            out Belt belt
        ))
        {
            belt.Id = after;
            _byId[after] = belt;
            Revision++;
        }
    }

    /// <summary>
    /// Takes an item off a piece and returns it, or returns null when there is none. A piece can carry three: one on
    /// top, one in its cell, and one on the way to a building.
    /// </summary>
    /// <param name="belt">The piece.</param>
    public BeltItem TakeItem(Belt belt)
    {
        BeltItem item = CarriedBy(belt).FirstOrDefault();
        if (item != null)
        {
            Remove(
                belt,
                item
            );
        }

        belt.ResetRetries();
        return item;
    }

    /// <summary>
    /// Takes one item off a stack on a piece, for a player who picks it up, or returns false when it is not there any
    /// more.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="item">The item or stack, one of <see cref="CarriedBy"/>.</param>
    public bool TakeOne(
        Belt belt,
        BeltItem item
    )
    {
        if (!CarriedBy(belt).Contains(item))
        {
            return false;
        }

        if (item == belt.Item)
        {
            belt.Joining = null;
        }

        item.Count--;
        if (item.Count == 0)
        {
            Remove(
                belt,
                item
            );
        }

        belt.ResetRetries();
        return true;
    }

    /// <summary>
    /// Returns the side a round robin takes its next item from, or null while no belt leads into it.
    ///
    /// Only sides with a belt that leads into it take turns, clockwise. Whether that belt has an item doesn't matter.
    /// </summary>
    /// <param name="belt">The round robin.</param>
    public Direction? NextFeeder(Belt belt)
    {
        for (int turn = 1; turn <= DirectionMath.Count; turn++)
        {
            Direction side = belt.LastFedFrom.Turn(turn);
            Belt source = At(belt.Cell.Step(side));
            if (source != null && BeltShape.Pushes(
                source,
                side.Opposite(),
                belt
            ))
            {
                return side;
            }
        }

        return null;
    }

    /// <summary>
    /// Returns the item that is on its way out over the front of a piece, or null.
    /// </summary>
    /// <param name="belt">The piece.</param>
    public BeltItem LeavingFrom(Belt belt)
    {
        if (belt.Leaving?.IsInBuilding == false)
        {
            return belt.Leaving;
        }

        Belt next = At(belt.Cell.Step(belt.Facing));
        BeltItem item = next?.Joining ?? next?.Item;
        return item?.HasArrived == false && item.Heading == belt.Facing ? item : null;
    }

    /// <summary>
    /// Returns the pieces next to a piece, with the side each one is on.
    /// </summary>
    /// <param name="belt">The piece.</param>
    public IEnumerable<(Direction Side, Belt Belt)> Around(Belt belt)
    {
        for (int turns = 0; turns < DirectionMath.Count; turns++)
        {
            Direction side = Direction.North.Turn(turns);
            Belt neighbour = At(belt.Cell.Step(side));
            if (neighbour != null)
            {
                yield return (side, neighbour);
            }
        }
    }

    /// <summary>
    /// Returns the items on a piece and on the pieces next to it, with the piece each one is on.
    /// </summary>
    /// <param name="belt">The piece.</param>
    public IEnumerable<(Belt Belt, BeltItem Item)> CarriedAround(Belt belt)
    {
        foreach (BeltItem item in CarriedBy(belt))
        {
            yield return (belt, item);
        }

        foreach ((_, Belt neighbour) in Around(belt))
        {
            foreach (BeltItem item in CarriedBy(neighbour))
            {
                yield return (neighbour, item);
            }
        }
    }

    /// <summary>
    /// Returns the states of all pieces that have one, and those of pieces that are not in the town now.
    /// </summary>
    public Dictionary<int, BeltState> Save()
    {
        var states = new Dictionary<int, BeltState>(_waiting);
        foreach (Belt belt in _byId.Values)
        {
            int? partner = belt.Partner?.Id ?? belt.AwaitedPartner;
            if (belt.Kind != BeltKind.RoundRobin && partner == null && !CarriedBy(belt).Any())
            {
                continue;
            }

            BeltItem leaving = belt.Leaving?.IsUndelivered == true ? belt.Leaving : null;
            states[belt.Id] = new BeltState
            {
                Item = belt.Item?.Name,
                Count = belt.Item?.Count ?? 0,
                Teleported = belt.Item?.Teleported ?? false,
                Leaving = leaving?.Name,
                LeavingCount = leaving?.Count ?? 0,
                LeavingTo = leaving?.Heading ?? Direction.North,
                OnTop = belt.OnTop?.Name,
                LastFedFrom = belt.Kind == BeltKind.RoundRobin ? belt.LastFedFrom : null,
                Partner = partner,
            };
        }

        return states;
    }

    /// <summary>
    /// Forgets all pieces, and keeps saved states for the ones that come back.
    /// </summary>
    /// <param name="states">The saved states by actor ID.</param>
    public void Load(Dictionary<int, BeltState> states)
    {
        _byId.Clear();
        _byCell.Clear();
        _belts.Clear();
        _waiting = new Dictionary<int, BeltState>(states);
        Revision++;
    }

    /// <summary>
    /// Gives a piece its cell, unless another one still has it.
    /// </summary>
    /// <param name="belt">The piece.</param>
    private void Enter(Belt belt)
    {
        if (_byCell.TryAdd(
            belt.Cell,
            belt
        ))
        {
            _belts.Add(belt);
        }
    }

    /// <summary>
    /// Takes the cell away from a piece, and gives it to one that waits for it.
    /// </summary>
    /// <param name="belt">The piece.</param>
    private void Leave(Belt belt)
    {
        if (!_belts.Remove(belt))
        {
            return;
        }

        _byCell.Remove(belt.Cell);
        Belt next = _byId.Values.FirstOrDefault(other => other != belt && other.Cell == belt.Cell);
        if (next != null)
        {
            Enter(next);
        }
    }

    /// <summary>
    /// Makes a pair of every two free teleporters of one color, the ones with the lowest actor IDs first. A pair lasts
    /// until one of them is deleted or gets another color, whatever else is built.
    /// </summary>
    private void LinkTeleporters()
    {
        if (IsCopy)
        {
            return;
        }

        List<Belt> teleporters = _byId.Values.Where(belt => belt.Kind == BeltKind.Teleporter).OrderBy(belt => belt.Id).ToList();
        foreach (Belt teleporter in teleporters)
        {
            if (teleporter.Partner != null && teleporter.Partner.Setup.Look != teleporter.Setup.Look)
            {
                Unlink(teleporter);
            }

            FindAwaited(teleporter);
        }

        IEnumerable<Belt> free = teleporters.Where(teleporter => teleporter.Partner == null && teleporter.AwaitedPartner == null);
        foreach (IGrouping<int, Belt> color in free.ToList().GroupBy(belt => belt.Setup.Look))
        {
            List<Belt> ends = color.ToList();
            for (int i = 0; i + 1 < ends.Count; i += 2)
            {
                Link(
                    ends[i],
                    ends[i + 1]
                );
            }
        }
    }

    /// <summary>
    /// Gives a teleporter the partner it had when the town was saved, as soon as that one is there. Stops waiting for
    /// one that can't be its partner any more.
    /// </summary>
    /// <param name="teleporter">The teleporter.</param>
    private void FindAwaited(Belt teleporter)
    {
        if (teleporter.AwaitedPartner is not int id || _waiting.ContainsKey(id))
        {
            return;
        }

        teleporter.AwaitedPartner = null;
        Belt partner = Find(id);
        if (partner?.Kind == BeltKind.Teleporter
            && partner != teleporter
            && partner.Partner == null
            && partner.Setup.Look == teleporter.Setup.Look)
        {
            Link(
                teleporter,
                partner
            );
        }
    }
}
