using System;
using System.Numerics;
using GoGoTownMods.ConveyorBelts.Core.Coop;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// An item or a stack of the same item on the belts.
/// </summary>
public sealed class BeltItem
{
    /// <summary>
    /// The farthest an item can start into the next cell, so it never skips a piece.
    /// </summary>
    private const float MaxOvershoot = 0.99f;

    /// <summary>
    /// How far two computers may have moved the same item apart, in cells.
    /// </summary>
    private const float MaxDrift = 0.001f;

    /// <summary>
    /// How far the last step went past the middle of the cell.
    /// </summary>
    private float _overshoot;

    /// <summary>
    /// How far it travels until the building takes it, while it is undelivered.
    /// </summary>
    private float _wall;

    /// <summary>
    /// True once a building has it.
    /// </summary>
    private bool _isDelivered;

    /// <summary>
    /// Creates an item on a belt.
    /// </summary>
    /// <param name="name">The item's asset name.</param>
    /// <param name="count">How many items are in the stack.</param>
    /// <param name="heading">The direction it moves in.</param>
    /// <param name="travel">How far it has come, like <see cref="Travel"/>.</param>
    public BeltItem(
        string name,
        int count,
        Direction heading,
        float travel
    )
    {
        Name = name;
        Count = count;
        Heading = heading;
        Travel = travel;
    }

    /// <summary>
    /// Creates the item that the host describes to a guest.
    /// </summary>
    /// <param name="state">The description.</param>
    internal BeltItem(ItemState state)
    {
        Id = state.Id;
        Name = state.Name;
        Follow(state);
    }

    /// <summary>
    /// Asset name of the game's item type.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Number of items in the stack.
    /// </summary>
    public int Count { get; internal set; }

    /// <summary>
    /// How many items it left behind on the stack it was taken off, so they were below it.
    /// </summary>
    public int Below { get; internal set; }

    /// <summary>
    /// The direction it moved in to get onto its piece.
    /// </summary>
    public Direction Heading { get; internal set; }

    /// <summary>
    /// How far it has come: 0 in the middle of the last cell, 1 in the middle of its own.
    /// </summary>
    public float Travel { get; internal set; }

    /// <summary>
    /// True when it came out of a teleporter that it has not left yet.
    /// </summary>
    public bool Teleported { get; internal set; }

    /// <summary>
    /// True while it slides towards a building that does not have it yet.
    /// </summary>
    public bool IsUndelivered { get; private set; }

    /// <summary>
    /// True once a building has it and shows it. That is a frame after the building got it, so it never disappears in
    /// between.
    /// </summary>
    public bool IsInBuilding { get; private set; }

    /// <summary>
    /// True once it is in the middle of its cell.
    /// </summary>
    public bool HasArrived => Travel >= 1f;

    /// <summary>
    /// The number that host and guests know it by, or 0 while no guest has heard of it.
    /// </summary>
    internal int Id { get; set; }

    /// <summary>
    /// True while it waits at the wall of a building.
    /// </summary>
    internal bool IsAtWall => IsUndelivered && Travel >= _wall;

    /// <summary>
    /// Describes it to guests.
    /// </summary>
    /// <param name="origin">The place it had in a building or a player's hands, or null.</param>
    internal ItemState Describe(Vector3? origin)
    {
        return new ItemState
        {
            Id = Id,
            Name = Name,
            Count = Count,
            Below = Below,
            Heading = Heading,
            Travel = Travel,
            Teleported = Teleported,
            IsUndelivered = IsUndelivered,
            IsDelivered = _isDelivered,
            IsInBuilding = IsInBuilding,
            Wall = _wall,
            Origin = origin,
        };
    }

    /// <summary>
    /// Brings a guest's item up to date.
    /// </summary>
    /// <param name="state">The host's description of it.</param>
    internal void Follow(ItemState state)
    {
        Count = state.Count;
        Below = state.Below;
        Heading = state.Heading;
        Travel = state.Travel;
        Teleported = state.Teleported;
        IsUndelivered = state.IsUndelivered;
        IsInBuilding = state.IsInBuilding;
        _isDelivered = state.IsDelivered;
        _wall = state.Wall;
        _overshoot = 0f;
    }

    /// <summary>
    /// Returns true when a guest's item is up to date.
    /// </summary>
    /// <param name="copy">The guest's item.</param>
    internal bool IsSameAs(BeltItem copy)
    {
        return Id == copy.Id
            && Count == copy.Count
            && Below == copy.Below
            && Heading == copy.Heading
            && Teleported == copy.Teleported
            && IsUndelivered == copy.IsUndelivered
            && IsInBuilding == copy.IsInBuilding
            && _isDelivered == copy._isDelivered
            && Math.Abs(Travel - copy.Travel) < MaxDrift;
    }

    /// <summary>
    /// Moves it along, and keeps the part of the step past the middle for <see cref="Depart"/>.
    /// </summary>
    /// <param name="cells">How many cells it moves.</param>
    internal void Advance(float cells)
    {
        if (IsUndelivered)
        {
            StopAtWall(Travel + cells);
            return;
        }

        IsInBuilding = _isDelivered;
        _overshoot = HasArrived ? 0f : Math.Clamp(
            Travel + cells - 1f,
            0f,
            MaxOvershoot
        );
        Travel = Math.Min(
            1f,
            Travel + cells
        );
    }

    /// <summary>
    /// Starts it on the way to the next cell.
    /// </summary>
    /// <param name="heading">The direction it moves in.</param>
    internal void Depart(Direction heading)
    {
        Travel = _overshoot;
        _overshoot = 0f;
        Heading = heading;
        Teleported = false;
    }

    /// <summary>
    /// Starts it on the way to a building, which gets it at its wall.
    /// </summary>
    /// <param name="heading">The direction it moves in.</param>
    /// <param name="wall">How far it travels until the building takes it.</param>
    internal void DepartToBuilding(
        Direction heading,
        float wall
    )
    {
        Depart(heading);
        IsUndelivered = true;
        _wall = wall;
        StopAtWall(Travel);
    }

    /// <summary>
    /// Takes note that the building has it now. From here on it only slides along to be drawn.
    /// </summary>
    internal void Deliver()
    {
        IsUndelivered = false;
        _isDelivered = true;
        Travel = Math.Min(
            1f,
            Travel + _overshoot
        );
        _overshoot = 0f;
    }

    /// <summary>
    /// Puts it back in the middle of its cell, when it can't go to the building after all.
    /// </summary>
    internal void Return()
    {
        IsUndelivered = false;
        Travel = 1f;
        _overshoot = 0f;
    }

    /// <summary>
    /// Takes items off the stack and returns them as a stack of their own, in the same place.
    /// </summary>
    /// <param name="count">How many items to take.</param>
    internal BeltItem Split(int count)
    {
        Count -= count;
        return new BeltItem(
            Name,
            count,
            Heading,
            Travel
        )
        {
            _overshoot = _overshoot,
            Below = Count,
        };
    }

    /// <summary>
    /// Moves it, but not past the wall of its building, and keeps the part of the step past it for
    /// <see cref="Deliver"/>.
    /// </summary>
    /// <param name="travel">How far it would come without the wall.</param>
    private void StopAtWall(float travel)
    {
        Travel = Math.Min(
            _wall,
            travel
        );
        _overshoot = travel - Travel;
    }
}
