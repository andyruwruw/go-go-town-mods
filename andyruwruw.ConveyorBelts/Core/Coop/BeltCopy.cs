using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace GoGoTownMods.ConveyorBelts.Core.Coop;

/// <summary>
/// A network that shows the belts of the host. It moves the items along by itself, and everything else that happens
/// comes in as changes.
///
/// Every guest has one. The host has one too, to know what the guests see and what it still has to tell them.
/// </summary>
internal sealed class BeltCopy
{
    /// <summary>
    /// How many items it remembers that are gone, before it looks for them.
    /// </summary>
    private const int SpareItems = 100;

    /// <summary>
    /// Raised when an item comes out of a building or a player's hands, with the place it had there, in Unity's world.
    /// </summary>
    public event Action<Belt, BeltItem, Vector3> Appeared;

    /// <summary>
    /// How far the items move in one step.
    /// </summary>
    private readonly KindSteps _cells;

    /// <summary>
    /// The items by <see cref="BeltItem.Id"/>, so that one that moves on to the next piece stays the same object.
    /// </summary>
    private readonly Dictionary<int, BeltItem> _items = new();

    /// <summary>
    /// The number of items at which it looks for ones that are gone.
    /// </summary>
    private int _mostItems = SpareItems;

    /// <summary>
    /// Creates a copy without pieces.
    /// </summary>
    /// <param name="network">The network to show the belts in. Only this class may change it.</param>
    /// <param name="speed">
    /// Returns the speed of a kind of piece on the host, as a factor. Null for the same speed everywhere.
    /// </param>
    public BeltCopy(
        BeltNetwork network,
        Func<BeltKind, float> speed = null
    )
    {
        Network = network;
        _cells = new KindSteps(speed);
    }

    /// <summary>
    /// The pieces with their items.
    /// </summary>
    public BeltNetwork Network { get; }

    /// <summary>
    /// Moves all items along.
    /// </summary>
    /// <param name="cells">How many cells a piece at normal speed moves its item.</param>
    public void Advance(float cells)
    {
        // Even a step of no length tells items that they have arrived.
        if (cells <= 0f)
        {
            return;
        }

        _cells.Start(cells);
        foreach (Belt belt in Network.Belts)
        {
            belt.MoveItems(_cells.On(belt));
        }
    }

    /// <summary>
    /// Makes a change.
    /// </summary>
    /// <param name="change">The change.</param>
    public void Apply(PieceChange change)
    {
        if (change.IsGone)
        {
            Network.Remove(change.Id);
            return;
        }

        if (change.Place != null)
        {
            Put(
                change.Id,
                change.Place
            );
        }

        Belt belt = change.Load == null ? null : Network.Find(change.Id);
        if (belt != null)
        {
            Load(
                belt,
                change.Load
            );
        }
    }

    /// <summary>
    /// Forgets all pieces and items.
    /// </summary>
    public void Clear()
    {
        Network.Load(new Dictionary<int, BeltState>());
        _items.Clear();
        _mostItems = SpareItems;
    }

    /// <summary>
    /// Adds a piece or updates it.
    /// </summary>
    /// <param name="id">Its actor ID.</param>
    /// <param name="place">Its place and settings.</param>
    private void Put(
        int id,
        PiecePlace place
    )
    {
        if (Network.Find(id) is Belt known && known.Kind != place.Kind)
        {
            Network.Remove(id);
        }

        Network.Put(
            id,
            place.Kind,
            place.Cell,
            place.Facing,
            place.Setup
        );
    }

    /// <summary>
    /// Puts items on a piece in place of the ones it has.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="load">The items.</param>
    private void Load(
        Belt belt,
        PieceLoad load
    )
    {
        belt.Item = ItemOf(load.Item);
        belt.Joining = ItemOf(load.Joining);
        belt.Leaving = ItemOf(load.Leaving);
        belt.OnTop = ItemOf(load.OnTop);
        belt.LastFedFrom = load.LastFedFrom;
        belt.Teleports = load.Teleports;
        if (belt.Partner?.Id != load.Partner)
        {
            BeltNetwork.Pair(
                belt,
                load.Partner is int partner ? Network.Find(partner) : null
            );
        }

        foreach (ItemState state in new[] { load.Item, load.OnTop })
        {
            if (state?.Origin is Vector3 origin)
            {
                Appeared?.Invoke(
                    belt,
                    _items[state.Id],
                    origin
                );
            }
        }

        if (_items.Count > _mostItems)
        {
            ForgetGone();
        }
    }

    /// <summary>
    /// Finds or makes the item a state describes, and brings it up to date. Returns null for null.
    /// </summary>
    /// <param name="state">The state, or null.</param>
    private BeltItem ItemOf(ItemState state)
    {
        if (state == null)
        {
            return null;
        }

        if (!_items.TryGetValue(
            state.Id,
            out BeltItem item
        ))
        {
            item = new BeltItem(state);
            _items.Add(
                state.Id,
                item
            );
        }

        item.Follow(state);
        return item;
    }

    /// <summary>
    /// Forgets the items that are on no piece any more.
    /// </summary>
    private void ForgetGone()
    {
        var there = new HashSet<BeltItem>(Network.Belts.SelectMany(belt => belt.Items));
        foreach (int id in _items.Where(item => !there.Contains(item.Value)).Select(item => item.Key).ToList())
        {
            _items.Remove(id);
        }

        _mostItems = (_items.Count * 2) + SpareItems;
    }
}
