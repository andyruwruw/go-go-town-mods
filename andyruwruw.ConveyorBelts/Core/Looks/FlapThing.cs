using System.Numerics;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// An item or a stack of them near the flaps of a gate.
/// </summary>
public sealed class FlapThing
{
    /// <summary>
    /// The shape of one item.
    /// </summary>
    public ItemShape Shape { get; init; }

    /// <summary>
    /// Quarter turns from north to the direction the gate faces. Items don't turn with their belt.
    /// </summary>
    public int Turns { get; init; }

    /// <summary>
    /// The base of the lowest item: how far to the right of the middle of the gate, how high above the piece's floor,
    /// and how far outside of the flaps.
    /// </summary>
    public Vector3 Place { get; init; }

    /// <summary>
    /// Height of the items below the highest one.
    /// </summary>
    public float Pile { get; init; }

    /// <summary>
    /// Returns how high the top of the stack is at a place, or negative infinity beside it.
    /// </summary>
    /// <param name="right">How far the place is to the right of the middle of the gate.</param>
    /// <param name="outwards">How far it is outside of the flaps.</param>
    public float TopAt(
        float right,
        float outwards
    )
    {
        float x = right - Place.X;
        float z = outwards - Place.Z;
        return Place.Y + Pile + (Turns % DirectionMath.Count) switch
        {
            0 => Shape.TopAt(
                x,
                z
            ),
            1 => Shape.TopAt(
                z,
                -x
            ),
            2 => Shape.TopAt(
                -x,
                -z
            ),
            _ => Shape.TopAt(
                -z,
                x
            ),
        };
    }
}
