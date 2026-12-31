using System;
using System.Collections.Generic;
using System.Linq;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The shape of a piece between its neighbours. Pieces with equal shapes can share a model.
/// </summary>
public sealed class PieceShape : IEquatable<PieceShape>
{
    /// <summary>
    /// The four sides, by quarter turns from the front to the right.
    /// </summary>
    private readonly SideShape[] _sides;

    /// <summary>
    /// Creates a shape.
    /// </summary>
    /// <param name="sides">The four sides, by quarter turns from the front to the right.</param>
    public PieceShape(IEnumerable<SideShape> sides)
    {
        _sides = sides.ToArray();
    }

    /// <summary>
    /// Returns the shape of a side.
    /// </summary>
    /// <param name="turns">Quarter turns from the front to the right: 0 front, 1 right, 2 back, 3 left.</param>
    public SideShape this[int turns] => _sides[turns % DirectionMath.Count];

    /// <summary>
    /// Returns true when both shapes look the same.
    /// </summary>
    /// <param name="other">The other shape, or null.</param>
    public bool Equals(PieceShape other)
    {
        return other != null && _sides.SequenceEqual(other._sides);
    }

    /// <summary>
    /// Returns true when the other object is a shape that looks the same.
    /// </summary>
    /// <param name="obj">The other object, or null.</param>
    public override bool Equals(object obj)
    {
        return Equals(obj as PieceShape);
    }

    /// <summary>
    /// Returns the same number for equal shapes.
    /// </summary>
    public override int GetHashCode()
    {
        return HashCode.Combine(
            _sides[0],
            _sides[1],
            _sides[2],
            _sides[3]
        );
    }
}
