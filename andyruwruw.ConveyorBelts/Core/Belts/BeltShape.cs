namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// Decides which sides of a piece let items in and out. No side does both, so pieces that face each other jam. Items
/// get onto a teleporter from every side, and only grabbers take them off.
/// </summary>
public static class BeltShape
{
    /// <summary>
    /// Returns true when a grabber takes items from the piece behind it, even when that piece points elsewhere.
    ///
    /// It only takes from conveyors, teleporters, and grabbers, and never from a grabber that stands back to back with
    /// it.
    /// </summary>
    /// <param name="grabber">The piece that takes them.</param>
    /// <param name="source">The piece they are taken from.</param>
    public static bool Pulls(
        Belt grabber,
        Belt source
    )
    {
        return grabber.IsGrabber
            && grabber.Back == source.Cell
            && (source.Kind is BeltKind.Conveyor or BeltKind.Teleporter || (source.IsGrabber && source.Back != grabber.Cell));
    }

    /// <summary>
    /// Returns true when a piece can hand items on in a direction.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="direction">The direction the items leave in.</param>
    public static bool Exits(
        Belt belt,
        Direction direction
    )
    {
        return belt.Kind switch
        {
            BeltKind.RotatingGrabber => direction == belt.Facing.Turn((int)belt.Exit),
            BeltKind.Sorter => direction != belt.Facing.Opposite(),
            BeltKind.Teleporter => false,
            _ => direction == belt.Facing,
        };
    }

    /// <summary>
    /// Returns true when a piece takes items from the piece on one of its sides.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="direction">The side the items come from.</param>
    public static bool Enters(
        Belt belt,
        Direction direction
    )
    {
        return belt.Kind == BeltKind.Teleporter || (direction != belt.Facing && !Exits(
            belt,
            direction
        ));
    }

    /// <summary>
    /// Returns true when a piece can hand items to the one next to it.
    /// </summary>
    /// <param name="source">The piece that hands them on.</param>
    /// <param name="direction">The direction from there to the other piece.</param>
    /// <param name="target">The piece that gets them.</param>
    public static bool Pushes(
        Belt source,
        Direction direction,
        Belt target
    )
    {
        return Exits(
            source,
            direction
        ) && Enters(
            target,
            direction.Opposite()
        );
    }
}
