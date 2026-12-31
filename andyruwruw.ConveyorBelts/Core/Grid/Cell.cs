using System;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// One cell of a level's grid. The town and every separate interior are levels.
/// </summary>
public readonly struct Cell : IEquatable<Cell>
{
    /// <summary>
    /// Creates a cell.
    /// </summary>
    /// <param name="level">The game's number for the level in this session.</param>
    /// <param name="x">The first grid coordinate.</param>
    /// <param name="y">The second grid coordinate.</param>
    public Cell(
        int level,
        int x,
        int y
    )
    {
        Level = level;
        X = x;
        Y = y;
    }

    /// <summary>
    /// Returns true when both are the same cell.
    /// </summary>
    /// <param name="left">The first cell.</param>
    /// <param name="right">The second cell.</param>
    public static bool operator ==(
        Cell left,
        Cell right
    )
    {
        return left.Equals(right);
    }

    /// <summary>
    /// Returns true when they are different cells.
    /// </summary>
    /// <param name="left">The first cell.</param>
    /// <param name="right">The second cell.</param>
    public static bool operator !=(
        Cell left,
        Cell right
    )
    {
        return !left.Equals(right);
    }

    /// <summary>
    /// The game's number for the level in this session.
    /// </summary>
    public int Level { get; }

    /// <summary>
    /// The first grid coordinate, which grows to the east.
    /// </summary>
    public int X { get; }

    /// <summary>
    /// The second grid coordinate, which grows to the north.
    /// </summary>
    public int Y { get; }

    /// <summary>
    /// Returns the coordinates and the level as text for the log.
    /// </summary>
    public override string ToString()
    {
        return $"({X}, {Y}) on level {Level}";
    }

    /// <summary>
    /// Returns true when both are the same cell.
    /// </summary>
    /// <param name="other">The other cell.</param>
    public bool Equals(Cell other)
    {
        return Level == other.Level && X == other.X && Y == other.Y;
    }

    /// <summary>
    /// Returns the next cell in a direction.
    /// </summary>
    /// <param name="direction">The direction to go.</param>
    public Cell Step(Direction direction)
    {
        return new Cell(
            Level,
            X + direction.StepX(),
            Y + direction.StepY()
        );
    }

    /// <summary>
    /// Returns true when the object is the same cell.
    /// </summary>
    /// <param name="obj">The object to compare with.</param>
    public override bool Equals(object obj)
    {
        return obj is Cell other && Equals(other);
    }

    /// <summary>
    /// Returns the cell's hash code.
    /// </summary>
    public override int GetHashCode()
    {
        return HashCode.Combine(
            Level,
            X,
            Y
        );
    }
}
