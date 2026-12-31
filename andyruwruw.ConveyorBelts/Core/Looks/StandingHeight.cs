using System;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// How high somebody stands on a piece.
/// </summary>
public static class StandingHeight
{
    /// <summary>
    /// How wide the edge is over which they step up, in cells.
    /// </summary>
    private const float Edge = 0.5f - BeltSizes.HalfRails;

    /// <summary>
    /// Returns their height above the floor. It rises from the edge of the cell to the rails, but not where the belt
    /// goes on.
    /// </summary>
    /// <param name="shape">The shape of the piece.</param>
    /// <param name="lift">How far the piece is lifted above its floor.</param>
    /// <param name="right">How far they are to the right of the piece's middle, in cells.</param>
    /// <param name="ahead">How far they are ahead of it.</param>
    public static float At(
        PieceShape shape,
        float lift,
        float right,
        float ahead
    )
    {
        float[] outwards = { ahead, right, -ahead, -right };
        float share = 1f;
        for (int turns = 0; turns < DirectionMath.Count; turns++)
        {
            if (shape[turns].End is SideEnd.Round or SideEnd.Closed)
            {
                share = Math.Min(
                    share,
                    Math.Clamp(
                        (0.5f - outwards[turns]) / Edge,
                        0f,
                        1f
                    )
                );
            }
        }

        return (BeltSizes.Surface + lift) * share;
    }
}
