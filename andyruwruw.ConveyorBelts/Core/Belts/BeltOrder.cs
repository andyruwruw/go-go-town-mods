using System.Collections.Generic;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// Sorts pieces into the order they are updated in, so that a full line moves together.
/// </summary>
public static class BeltOrder
{
    /// <summary>
    /// Returns all pieces, each one after the pieces it delivers to.
    /// </summary>
    /// <param name="network">The pieces to sort.</param>
    public static List<Belt> Sort(BeltNetwork network)
    {
        List<Belt> order = new(network.Belts.Count);
        HashSet<Belt> seen = new();
        Stack<(Belt Belt, bool IsDone)> open = new();
        foreach (Belt start in network.Belts)
        {
            open.Push((start, false));
            while (open.Count > 0)
            {
                (Belt belt, bool isDone) = open.Pop();
                if (isDone)
                {
                    order.Add(belt);
                }
                else if (seen.Add(belt))
                {
                    open.Push((belt, true));
                    foreach (Belt earlier in Before(
                        network,
                        belt
                    ))
                    {
                        open.Push((earlier, false));
                    }
                }
            }
        }

        return order;
    }

    /// <summary>
    /// Returns the pieces that have to be updated before a piece: the ones it delivers to, and pickier grabbers that
    /// want the same item.
    /// </summary>
    /// <param name="network">All pieces.</param>
    /// <param name="belt">The piece.</param>
    private static IEnumerable<Belt> Before(
        BeltNetwork network,
        Belt belt
    )
    {
        if (belt.Partner != null)
        {
            yield return belt.Partner;
        }

        for (int i = 0; i < DirectionMath.Count; i++)
        {
            Direction direction = (Direction)i;
            Belt neighbour = network.At(belt.Cell.Step(direction));
            if (neighbour == null)
            {
                continue;
            }

            if (BeltShape.Pushes(
                belt,
                direction,
                neighbour
            ) || BeltShape.Pulls(
                neighbour,
                belt
            ))
            {
                yield return neighbour;
            }
            else if (BeltShape.Pushes(
                neighbour,
                direction.Opposite(),
                belt
            ) || BeltShape.Pulls(
                belt,
                neighbour
            ))
            {
                for (int side = 0; side < DirectionMath.Count; side++)
                {
                    Belt rival = network.At(neighbour.Cell.Step((Direction)side));
                    if (rival != null && rival != belt && BeltShape.Pulls(
                        rival,
                        neighbour
                    ) && Rank(rival) > Rank(belt))
                    {
                        yield return rival;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Returns how picky a piece is: 2 for a grabber with an item set, 1 for other grabbers, 0 for the rest.
    /// </summary>
    /// <param name="belt">The piece.</param>
    private static int Rank(Belt belt)
    {
        if (!belt.IsGrabber)
        {
            return 0;
        }

        return belt.Filter() == null ? 1 : 2;
    }
}
