namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// Turns directions and steps in them.
/// </summary>
public static class DirectionMath
{
    /// <summary>
    /// Number of directions.
    /// </summary>
    public const int Count = 4;

    /// <summary>
    /// Returns the direction after some quarter turns.
    /// </summary>
    /// <param name="direction">The direction to turn.</param>
    /// <param name="quarterTurns">Number of quarter turns clockwise. Negative for counter-clockwise.</param>
    public static Direction Turn(
        this Direction direction,
        int quarterTurns
    )
    {
        return (Direction)((((int)direction + quarterTurns) % Count + Count) % Count);
    }

    /// <summary>
    /// Returns how many quarter turns clockwise lead from one direction to another, 0 to 3.
    /// </summary>
    /// <param name="direction">The direction after the turns.</param>
    /// <param name="from">The direction before the turns.</param>
    public static int TurnsFrom(
        this Direction direction,
        Direction from
    )
    {
        return (int)direction.Turn(-(int)from);
    }

    /// <summary>
    /// Returns the opposite direction.
    /// </summary>
    /// <param name="direction">The direction to turn around.</param>
    public static Direction Opposite(this Direction direction)
    {
        return direction.Turn(2);
    }

    /// <summary>
    /// Returns how one step changes the first grid coordinate: by 1, 0, or -1.
    /// </summary>
    /// <param name="direction">The direction of the step.</param>
    public static int StepX(this Direction direction)
    {
        return direction switch
        {
            Direction.East => 1,
            Direction.West => -1,
            _ => 0,
        };
    }

    /// <summary>
    /// Returns how one step changes the second grid coordinate: by 1, 0, or -1.
    /// </summary>
    /// <param name="direction">The direction of the step.</param>
    public static int StepY(this Direction direction)
    {
        return direction switch
        {
            Direction.North => 1,
            Direction.South => -1,
            _ => 0,
        };
    }
}
