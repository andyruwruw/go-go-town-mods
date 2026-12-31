using System.Numerics;

namespace GoGoTownMods.ConveyorBelts.Core.Coop;

/// <summary>
/// An item or stack on a piece at one moment, as the host describes it to guests.
/// </summary>
internal sealed class ItemState
{
    /// <summary>
    /// The number of the item, which it keeps on its way over all pieces.
    /// </summary>
    public int Id { get; init; }

    /// <summary>
    /// The item's asset name.
    /// </summary>
    public string Name { get; init; }

    /// <summary>
    /// Number of items in the stack.
    /// </summary>
    public int Count { get; init; }

    /// <summary>
    /// How many items it left behind on the stack it was taken off.
    /// </summary>
    public int Below { get; init; }

    /// <summary>
    /// The direction it moves in.
    /// </summary>
    public Direction Heading { get; init; }

    /// <summary>
    /// How far it has come.
    /// </summary>
    public float Travel { get; init; }

    /// <summary>
    /// True when it came out of a teleporter that it has not left yet.
    /// </summary>
    public bool Teleported { get; init; }

    /// <summary>
    /// True while it slides towards a building that does not have it yet.
    /// </summary>
    public bool IsUndelivered { get; init; }

    /// <summary>
    /// True once a building has it.
    /// </summary>
    public bool IsDelivered { get; init; }

    /// <summary>
    /// True once a building has it and shows it.
    /// </summary>
    public bool IsInBuilding { get; init; }

    /// <summary>
    /// How far it travels until the building takes it, while it is undelivered.
    /// </summary>
    public float Wall { get; init; }

    /// <summary>
    /// The place it had in a building or a player's hands, in Unity's world. Only set when guests first hear of it.
    /// </summary>
    public Vector3? Origin { get; init; }
}
