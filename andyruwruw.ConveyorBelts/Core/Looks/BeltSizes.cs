using System;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The sizes of the pieces, in cells. A cell is 1 by 1, and pieces point along +Z from their middle.
/// </summary>
public static class BeltSizes
{
    /// <summary>
    /// Height of the belt above the floor.
    /// </summary>
    public const float Surface = Axle + Roller;

    /// <summary>
    /// Half the width of the belt.
    /// </summary>
    public const float HalfBelt = 0.28f;

    /// <summary>
    /// Half the width of the belt with its rails.
    /// </summary>
    public const float HalfRails = 0.34f;

    /// <summary>
    /// Height of the rails above the floor.
    /// </summary>
    public const float RailTop = Axle + RailRadius;

    /// <summary>
    /// Height of the axles at the ends, which the belt loops around.
    /// </summary>
    public const float Axle = 0.1f;

    /// <summary>
    /// How far the belt is from the axle it loops around.
    /// </summary>
    public const float Roller = 0.07f;

    /// <summary>
    /// How far the rounded end of a rail is from the axle.
    /// </summary>
    public const float RailRadius = 0.1f;

    /// <summary>
    /// The end of a belt that has nothing behind or in front of it.
    /// </summary>
    public const float RoundReach = 0.47f;

    /// <summary>
    /// The start of a belt that is only fed from the side: just behind the belt that joins it.
    /// </summary>
    public const float CornerReach = HalfBelt + RailRadius;

    /// <summary>
    /// The end of a belt that runs on into the next piece.
    /// </summary>
    public const float StraightReach = 0.5f;

    /// <summary>
    /// The end of a belt that joins the side of the belt in the next cell.
    /// </summary>
    public const float JoinedReach = 1f - HalfBelt;

    /// <summary>
    /// The farthest a belt reaches out to a building.
    /// </summary>
    public const float LongestReach = 1.1f;

    /// <summary>
    /// The radius of the round base of a piece without a belt.
    /// </summary>
    public const float HubRadius = 0.46f;

    /// <summary>
    /// Height of the top of that base. The belts of the neighbours run in under its edge.
    /// </summary>
    public const float HubTop = 0.18f;

    /// <summary>
    /// The end of a belt that leads to the round base in the next cell. Its corners just touch the base.
    /// </summary>
    public const float HubReach = 0.64f;

    /// <summary>
    /// Height of the highest part of a gate above the floor.
    /// </summary>
    public const float GateTop = 0.72f;

    /// <summary>
    /// Height of the underside of a gate above the floor.
    /// </summary>
    public const float GateBottom = 0.6f;

    /// <summary>
    /// How deep a gate is, in the direction of the belt.
    /// </summary>
    public const float GateDepth = 0.12f;

    /// <summary>
    /// Half the width of a gate.
    /// </summary>
    public const float HalfGate = 0.43f;

    /// <summary>
    /// How far an item goes into a building's wall until the building takes it.
    /// </summary>
    private const float InsideWall = 0.12f;

    /// <summary>
    /// Returns where the outer edge of a gate is, in cells from the middle of the piece. It stands against a building,
    /// and otherwise inside the piece's own cell.
    /// </summary>
    /// <param name="side">The side the gate is on.</param>
    public static float GateAt(SideShape side)
    {
        return side.End == SideEnd.Building || side.Reach < StraightReach ? side.Reach : StraightReach;
    }

    /// <summary>
    /// Returns where items change hands with a building, in cells from the middle of the piece.
    /// </summary>
    /// <param name="wall">How far the building's wall is from there.</param>
    public static float HandOverAt(float wall)
    {
        return Math.Min(
            1f,
            ReachTo(wall) + InsideWall
        );
    }

    /// <summary>
    /// Returns how far a belt reaches out to a building.
    /// </summary>
    /// <param name="wall">How far the building's wall is from the middle of the piece.</param>
    public static float ReachTo(float wall)
    {
        return Math.Clamp(
            wall,
            CornerReach,
            LongestReach
        );
    }

    /// <summary>
    /// Returns where the flaps of a gate hang, in cells from the middle of the piece.
    /// </summary>
    /// <param name="side">The side the gate is on.</param>
    public static float FlapsAt(SideShape side)
    {
        return GateAt(side) - (GateDepth / 2f);
    }
}
