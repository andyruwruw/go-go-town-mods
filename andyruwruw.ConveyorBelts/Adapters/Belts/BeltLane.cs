using GoGoTownMods.ConveyorBelts.Core;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// A piece as <see cref="BeltWalkers"/> sees it. It never changes, so all threads can read it.
/// </summary>
public sealed class BeltLane
{
    /// <summary>
    /// The kind of piece.
    /// </summary>
    public BeltKind Kind { get; init; }

    /// <summary>
    /// The direction of its front.
    /// </summary>
    public Direction Facing { get; init; }

    /// <summary>
    /// The direction the belt runs in.
    /// </summary>
    public Direction Towards { get; init; }

    /// <summary>
    /// True when it moves people.
    /// </summary>
    public bool IsMoving { get; init; }

    /// <summary>
    /// The middle of the piece, in the grid's own coordinates.
    /// </summary>
    public Vector3 Middle { get; init; }

    /// <summary>
    /// The middle of the piece, in Unity's world.
    /// </summary>
    public Vector3 Centre { get; init; }

    /// <summary>
    /// Its shape.
    /// </summary>
    public PieceShape Shape { get; init; }

    /// <summary>
    /// How far it is lifted above the floor, in cells.
    /// </summary>
    public float Lift { get; init; }
}
