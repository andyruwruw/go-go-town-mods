using System.Collections.Generic;
using Core.Visuals;
using Core.Visuals.Types;
using GoGoTownMods.ConveyorBelts.Core;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Measures how far the models of buildings are from a piece. Many are smaller than the cells they stand in, and some
/// stand out of them.
/// </summary>
public static class ModelWalls
{
    /// <summary>
    /// The nearest a wall can be to the middle of the piece, in cells. Nearer models reach over the piece itself, like
    /// the ground of a yard.
    /// </summary>
    private const float Nearest = 0.35f;

    /// <summary>
    /// The farthest a wall can be from the middle of the piece, in cells.
    /// </summary>
    private const float Farthest = 1.05f;

    /// <summary>
    /// Returns the distance from the middle of a piece to the nearest wall that would stop its belt, in cells, or null
    /// when there is no such wall.
    /// </summary>
    /// <param name="actorIds">IDs of the building's actors.</param>
    /// <param name="belt">The cell of the piece.</param>
    /// <param name="next">The cell of the building.</param>
    public static float? Measure(
        IEnumerable<int> actorIds,
        Cell belt,
        Cell next
    )
    {
        if (!TownGrid.TryGetCentre(
            belt,
            out Vector3 from
        ))
        {
            return null;
        }

        Vector3 step = TownGrid.StepBetween(
            belt,
            next
        );
        float? wall = null;
        foreach (int actorId in actorIds)
        {
            if (!ActorVisuals.TryGetVisual(
                actorId,
                out ActorVisual visual
            ) || visual == null)
            {
                continue;
            }

            foreach (MeshRenderer part in visual.GetComponentsInChildren<MeshRenderer>())
            {
                float? distance = DistanceTo(
                    part.bounds,
                    from,
                    step
                );
                if (distance != null && !(wall <= distance) && IsPartOf(
                    part,
                    visual
                ))
                {
                    wall = distance;
                }
            }
        }

        return wall;
    }

    /// <summary>
    /// Returns true when a part belongs to a building itself, not to an item that lies in it.
    /// </summary>
    /// <param name="part">The part.</param>
    /// <param name="visual">The building's visual.</param>
    private static bool IsPartOf(
        MeshRenderer part,
        ActorVisual visual
    )
    {
        ActorVisual owner = part.GetComponentInParent<ActorVisual>();
        return owner != null && owner.Pointer == visual.Pointer;
    }

    /// <summary>
    /// Returns the distance to a box, or null when a belt would not run into it.
    /// </summary>
    /// <param name="box">The box.</param>
    /// <param name="from">The middle of the piece, on the floor.</param>
    /// <param name="step">The step to the next cell.</param>
    private static float? DistanceTo(
        Bounds box,
        Vector3 from,
        Vector3 step
    )
    {
        float cell = step.magnitude;
        Vector3 ahead = step / cell;
        var aside = new Vector3(
            ahead.z,
            0f,
            -ahead.x
        );
        Vector3 middle = (box.center - from) / cell;
        Vector3 half = box.extents / cell;
        float distance = Vector3.Dot(
            middle,
            ahead
        ) - HalfAlong(
            half,
            ahead
        );
        bool isInWay = Mathf.Abs(Vector3.Dot(
            middle,
            aside
        )) - HalfAlong(
            half,
            aside
        ) < BeltSizes.HalfBelt
            && middle.y + half.y > BeltSizes.Surface
            && middle.y - half.y < BeltSizes.GateBottom;
        return isInWay && distance >= Nearest && distance <= Farthest ? distance : null;
    }

    /// <summary>
    /// Returns half the size of a box along one of the grid's directions.
    /// </summary>
    /// <param name="half">Half the size of the box.</param>
    /// <param name="direction">The direction.</param>
    private static float HalfAlong(
        Vector3 half,
        Vector3 direction
    )
    {
        return Mathf.Abs(half.x * direction.x) + Mathf.Abs(half.z * direction.z);
    }
}
