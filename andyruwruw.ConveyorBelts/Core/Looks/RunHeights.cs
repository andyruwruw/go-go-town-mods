using System;
using System.Collections.Generic;
using System.Linq;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// Puts connected pieces at one height. Each kind of ground has its own height, so a belt from a path to dirt would
/// otherwise have a step.
/// </summary>
public static class RunHeights
{
    /// <summary>
    /// Heights are rounded to this, so pieces can share meshes.
    /// </summary>
    private const float Step = 0.005f;

    /// <summary>
    /// Returns how far to lift each piece above its floor, so that all connected ones are as high as the highest.
    /// </summary>
    /// <param name="network">The pieces.</param>
    /// <param name="shapes">The shapes of the pieces to lift.</param>
    /// <param name="floor">The height of the floor under a piece.</param>
    public static Dictionary<Belt, float> Lifts(
        BeltNetwork network,
        IReadOnlyDictionary<Belt, PieceShape> shapes,
        Func<Belt, float> floor
    )
    {
        var lifts = new Dictionary<Belt, float>();
        foreach (Belt start in shapes.Keys.Where(belt => !lifts.ContainsKey(belt)))
        {
            var run = new List<Belt> { start };
            var found = new HashSet<Belt> { start };
            for (int i = 0; i < run.Count; i++)
            {
                run.AddRange(Connected(
                    network,
                    shapes,
                    run[i]
                ).Where(found.Add));
            }

            float height = run.Max(floor);
            foreach (Belt belt in run)
            {
                lifts[belt] = MathF.Round((height - floor(belt)) / Step) * Step;
            }
        }

        return lifts;
    }

    /// <summary>
    /// Returns the neighbours that items go to or come from.
    /// </summary>
    /// <param name="network">The pieces.</param>
    /// <param name="shapes">Their shapes.</param>
    /// <param name="belt">The piece in the middle.</param>
    private static IEnumerable<Belt> Connected(
        BeltNetwork network,
        IReadOnlyDictionary<Belt, PieceShape> shapes,
        Belt belt
    )
    {
        return Enumerable.Range(
            0,
            DirectionMath.Count
        )
            .Where(turns => shapes[belt][turns].End is SideEnd.Straight or SideEnd.Joined or SideEnd.Hub or SideEnd.Open)
            .Select(turns => network.At(belt.Cell.Step(belt.Facing.Turn(turns))))
            .Where(neighbour => neighbour != null && shapes.ContainsKey(neighbour));
    }
}
