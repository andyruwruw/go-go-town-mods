using System;
using System.Collections.Generic;
using System.Linq;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// Decides how a piece looks between its neighbours: where its belt runs on, joins another, or loops under, and where
/// it gets a gate.
/// </summary>
public static class PieceShaper
{
    /// <summary>
    /// Returns true when a piece has a stopper on a side: at the front of a splitter, unless there is a gate.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="turns">Quarter turns from the front to the right.</param>
    /// <param name="side">The shape of the side.</param>
    public static bool HasStopper(
        BeltKind kind,
        int turns,
        SideShape side
    )
    {
        return kind == BeltKind.Splitter && turns == 0 && side.End != SideEnd.Building && !side.LeadsToGate;
    }

    /// <summary>
    /// Returns the shape of a piece without neighbours, such as one that is about to be placed.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="look">The number of its look.</param>
    public static PieceShape Alone(
        BeltKind kind,
        int look
    )
    {
        var network = new BeltNetwork();
        return Of(
            network,
            PutAlone(
                network,
                kind,
                look
            ),
            _ => null
        );
    }

    /// <summary>
    /// Returns the sides of a piece that can have a gate, by quarter turns from the front to the right.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="look">The number of its look.</param>
    public static IEnumerable<int> GateSides(
        BeltKind kind,
        int look
    )
    {
        Belt belt = PutAlone(
            new BeltNetwork(),
            kind,
            look
        );
        return Enumerable.Range(
            0,
            DirectionMath.Count
        ).Where(turns => ServesBuildings(
            belt,
            belt.Facing.Turn(turns)
        ));
    }

    /// <summary>
    /// Returns true when a piece has a gate on a side: always where grabbers take items, and everywhere else at a
    /// building. A rotating grabber also works as a corner, so it only has one where it grabs.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="turns">Quarter turns from the front to the right.</param>
    /// <param name="side">The shape of the side.</param>
    public static bool HasGate(
        BeltKind kind,
        int turns,
        SideShape side
    )
    {
        return side.End == SideEnd.Building
            || side.IsGrabbedFrom
            || (turns == GateOf(kind) && kind != BeltKind.RotatingGrabber);
    }

    /// <summary>
    /// Returns the sides nobody can walk through: those with a gate or stopper, unless a building stands behind it.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="shape">Its shape.</param>
    public static IEnumerable<int> BlockedSides(
        BeltKind kind,
        PieceShape shape
    )
    {
        return Enumerable.Range(
            0,
            DirectionMath.Count
        ).Where(turns => shape[turns].End != SideEnd.Building && (HasGate(
            kind,
            turns,
            shape[turns]
        ) || HasStopper(
            kind,
            turns,
            shape[turns]
        )));
    }

    /// <summary>
    /// Returns the sides the basket of a stacker is open to, by quarter turns from the front to the right: those that
    /// belts lead in from, or the back when there are none.
    /// </summary>
    /// <param name="shape">The shape of the stacker.</param>
    public static IReadOnlyList<int> OpenSides(PieceShape shape)
    {
        int[] sides = Enumerable.Range(
            1,
            DirectionMath.Count - 1
        ).Where(turns => shape[turns].End != SideEnd.Closed).ToArray();
        return sides.Length > 0 ? sides : new[] { 2 };
    }

    /// <summary>
    /// Returns the side a kind of piece has a gate of its own on, or null.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    public static int? GateOf(BeltKind kind)
    {
        return kind switch
        {
            BeltKind.Grabber or BeltKind.RotatingGrabber or BeltKind.SmartGrabber => 2,
            _ => null,
        };
    }

    /// <summary>
    /// Returns the shape of a piece.
    /// </summary>
    /// <param name="network">All pieces.</param>
    /// <param name="belt">The piece.</param>
    /// <param name="wall">
    /// Returns how far the building in a direction is from the middle of the piece, in cells, or null without one.
    /// </param>
    public static PieceShape Of(
        BeltNetwork network,
        Belt belt,
        Func<Direction, float?> wall
    )
    {
        List<SideShape> sides = Enumerable.Range(
            0,
            DirectionMath.Count
        )
            .Select(turns => SideOf(
                network,
                belt,
                turns,
                wall
            ))
            .ToList();
        SideShape back = sides[2];
        if (!belt.IsGrabber && back.End == SideEnd.Round && (sides[1].End == SideEnd.Open || sides[3].End == SideEnd.Open))
        {
            sides[2] = new SideShape(
                SideEnd.Round,
                BeltSizes.CornerReach
            );
        }

        return new PieceShape(sides);
    }

    /// <summary>
    /// Returns true when a piece takes items out of buildings on a side, or puts them in.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="direction">The direction of the side.</param>
    public static bool ServesBuildings(
        Belt belt,
        Direction direction
    )
    {
        return BeltShape.Exits(
            belt,
            direction
        ) || (belt.IsGrabber && direction == belt.Facing.Opposite());
    }

    /// <summary>
    /// Adds a piece to an empty network and returns it.
    /// </summary>
    /// <param name="network">The network.</param>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="look">The number of its look.</param>
    private static Belt PutAlone(
        BeltNetwork network,
        BeltKind kind,
        int look
    )
    {
        return network.Put(
            0,
            kind,
            default,
            Direction.North,
            new PieceSetup { Look = look }
        );
    }

    /// <summary>
    /// Returns the shape of one side.
    /// </summary>
    /// <param name="network">All pieces.</param>
    /// <param name="belt">The piece.</param>
    /// <param name="turns">Quarter turns from the front to the right.</param>
    /// <param name="wall">Returns how far the building in a direction is, or null without one.</param>
    private static SideShape SideOf(
        BeltNetwork network,
        Belt belt,
        int turns,
        Func<Direction, float?> wall
    )
    {
        Direction direction = belt.Facing.Turn(turns);
        Belt neighbour = network.At(belt.Cell.Step(direction));
        if (neighbour != null)
        {
            return Between(
                belt,
                neighbour,
                turns
            );
        }

        if (ServesBuildings(
            belt,
            direction
        ) && wall(direction) is float distance)
        {
            return new SideShape(
                SideEnd.Building,
                BeltSizes.ReachTo(distance)
            );
        }

        return Unconnected(
            belt,
            turns
        );
    }

    /// <summary>
    /// Returns the shape of the side towards another piece.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="neighbour">The other piece.</param>
    /// <param name="turns">Quarter turns from the front to the right.</param>
    private static SideShape Between(
        Belt belt,
        Belt neighbour,
        int turns
    )
    {
        Direction direction = belt.Facing.Turn(turns);
        bool isGiving = BeltShape.Pushes(
            belt,
            direction,
            neighbour
        ) || BeltShape.Pulls(
            neighbour,
            belt
        );
        bool isFed = BeltShape.Pushes(
            neighbour,
            direction.Opposite(),
            belt
        );
        bool isGrabbing = !isFed && BeltShape.Pulls(
            belt,
            neighbour
        );
        if (!isGiving && !isFed && !isGrabbing)
        {
            return Unconnected(
                belt,
                turns
            );
        }

        bool leadsToGate = isGiving && HasGate(
            neighbour.Kind,
            direction.Opposite().TurnsFrom(neighbour.Facing),
            default
        );
        bool isNextRound = PieceLooks.Middle(neighbour.Kind) == PieceMiddle.Round;
        bool isNextOpen = !RunsAlong(
            neighbour,
            direction.Opposite()
        );

        // A round piece only builds the way over to the next one where that one doesn't.
        bool isOpen = PieceLooks.Middle(belt.Kind) == PieceMiddle.Round
            ? isNextRound ? !isGiving : !isNextOpen
            : !RunsAlong(
                belt,
                direction
            );
        if (isOpen)
        {
            return new SideShape(
                SideEnd.Open,
                BeltSizes.HalfRails,
                isGrabbing,
                leadsToGate
            );
        }

        (SideEnd end, float reach) = isNextRound ? (SideEnd.Hub, BeltSizes.HubReach)
            : isNextOpen ? (SideEnd.Joined, BeltSizes.JoinedReach)
            : (SideEnd.Straight, BeltSizes.StraightReach);
        return new SideShape(
            end,
            reach,
            isGrabbing,
            leadsToGate
        );
    }

    /// <summary>
    /// Returns the shape of a side that nothing is connected to.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="turns">Quarter turns from the front to the right.</param>
    private static SideShape Unconnected(
        Belt belt,
        int turns
    )
    {
        return RunsAlong(
            belt,
            belt.Facing.Turn(turns)
        )
            ? new SideShape(
                SideEnd.Round,
                BeltSizes.RoundReach
            )
            : new SideShape(
                SideEnd.Closed,
                BeltSizes.HalfRails
            );
    }

    /// <summary>
    /// Returns true when a piece has a belt that runs out to a side: to its back, and to every exit. Round ones have
    /// none.
    /// </summary>
    /// <param name="belt">The piece.</param>
    /// <param name="direction">The direction of the side.</param>
    private static bool RunsAlong(
        Belt belt,
        Direction direction
    )
    {
        return PieceLooks.Middle(belt.Kind) != PieceMiddle.Round && (direction == belt.Facing.Opposite() || BeltShape.Exits(
            belt,
            direction
        ));
    }
}
