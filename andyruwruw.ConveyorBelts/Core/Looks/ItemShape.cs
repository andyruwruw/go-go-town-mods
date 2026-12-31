using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The shape of an item as the flaps of a gate feel it: how high it is at every place, seen from above. Its base is at
/// the origin.
/// </summary>
public sealed class ItemShape
{
    /// <summary>
    /// Number of places along each axis.
    /// </summary>
    private const int Places = 24;

    /// <summary>
    /// The largest and smallest radius, in cells.
    /// </summary>
    private const float MaxRadius = 0.6f;

    /// <summary>
    /// The smallest radius, in cells.
    /// </summary>
    private const float MinRadius = 0.05f;

    /// <summary>
    /// Number of sides the fingers of a claw can come from.
    /// </summary>
    private const int GripSides = 12;

    /// <summary>
    /// The height at each place, or negative infinity beside the item.
    /// </summary>
    private readonly float[] _tops = new float[Places * Places];

    /// <summary>
    /// Creates a shape from the surface of a model.
    /// </summary>
    /// <param name="corners">Its corners, in cells.</param>
    /// <param name="triangles">The numbers of the corners of each triangle.</param>
    public ItemShape(
        IReadOnlyList<Vector3> corners,
        IReadOnlyList<int> triangles
    )
    {
        Radius = Math.Clamp(
            corners.Max(corner => Math.Max(
                Math.Abs(corner.X),
                Math.Abs(corner.Z)
            )),
            MinRadius,
            MaxRadius
        );
        Array.Fill(
            _tops,
            float.NegativeInfinity
        );
        foreach (Vector3 corner in corners)
        {
            Raise(
                PlaceOf(corner.X),
                PlaceOf(corner.Z),
                corner.Y
            );
        }

        for (int i = 0; i < triangles.Count; i += 3)
        {
            Cover(
                corners[triangles[i]],
                corners[triangles[i + 1]],
                corners[triangles[i + 2]]
            );
        }

        GripRadius = Enumerable.Range(
            0,
            GripSides
        ).Max(side => ReachTo(360f * side / GripSides));
    }

    /// <summary>
    /// Returns the shape of a box, for an item with a model that can't be read.
    /// </summary>
    /// <param name="min">Its lowest corner.</param>
    /// <param name="max">Its highest corner.</param>
    public static ItemShape Box(
        Vector3 min,
        Vector3 max
    )
    {
        MeshData box = new MeshData().Box(
            min,
            max,
            0f
        );
        return new ItemShape(
            box.Vertices.ConvertAll(vertex => vertex.Position),
            box.Triangles
        );
    }

    /// <summary>
    /// How far the item reaches from its middle, in cells.
    /// </summary>
    public float Radius { get; }

    /// <summary>
    /// How far its upper half reaches from its middle to the fingers of a claw, in cells.
    /// </summary>
    public float GripRadius { get; }

    /// <summary>
    /// Returns how high the item is at a place, or negative infinity beside it.
    /// </summary>
    /// <param name="x">The place to the east of its middle, in cells.</param>
    /// <param name="z">The place to the north of its middle, in cells.</param>
    public float TopAt(
        float x,
        float z
    )
    {
        return Math.Abs(x) > Radius || Math.Abs(z) > Radius ? float.NegativeInfinity : _tops[(PlaceOf(z) * Places) + PlaceOf(x)];
    }

    /// <summary>
    /// Returns how far the middle of a place is from the middle of the item.
    /// </summary>
    /// <param name="place">Its number.</param>
    private float MiddleOf(int place)
    {
        return ((place + 0.5f) / Places * 2f * Radius) - Radius;
    }

    /// <summary>
    /// Returns how far the upper half of the item reaches in a direction.
    /// </summary>
    /// <param name="degrees">The direction, as an angle from the north to the east.</param>
    private float ReachTo(float degrees)
    {
        (float x, float z) = MathF.SinCos(degrees * MathF.PI / 180f);
        float half = _tops.Max() / 2f;
        return Enumerable.Range(
            1,
            Places
        ).Select(step => step * Radius / Places).LastOrDefault(reach => TopAt(
            x * reach,
            z * reach
        ) >= half);
    }

    /// <summary>
    /// Raises every place that has its middle below a triangle.
    /// </summary>
    /// <param name="a">The first corner.</param>
    /// <param name="b">The second corner.</param>
    /// <param name="c">The third corner.</param>
    private void Cover(
        Vector3 a,
        Vector3 b,
        Vector3 c
    )
    {
        float area = ((b.Z - c.Z) * (a.X - c.X)) + ((c.X - b.X) * (a.Z - c.Z));
        if (Math.Abs(area) < 1e-9f)
        {
            return;
        }

        int right = PlaceOf(Math.Max(
            a.X,
            Math.Max(
                b.X,
                c.X
            )
        ));
        int far = PlaceOf(Math.Max(
            a.Z,
            Math.Max(
                b.Z,
                c.Z
            )
        ));
        for (int column = PlaceOf(Math.Min(
            a.X,
            Math.Min(
                b.X,
                c.X
            )
        )); column <= right; column++)
        {
            for (int row = PlaceOf(Math.Min(
                a.Z,
                Math.Min(
                    b.Z,
                    c.Z
                )
            )); row <= far; row++)
            {
                float x = MiddleOf(column) - c.X;
                float z = MiddleOf(row) - c.Z;
                float shareA = (((b.Z - c.Z) * x) + ((c.X - b.X) * z)) / area;
                float shareB = (((c.Z - a.Z) * x) + ((a.X - c.X) * z)) / area;
                if (shareA >= 0f && shareB >= 0f && shareA + shareB <= 1f)
                {
                    Raise(
                        column,
                        row,
                        c.Y + ((a.Y - c.Y) * shareA) + ((b.Y - c.Y) * shareB)
                    );
                }
            }
        }
    }

    /// <summary>
    /// Raises a place to a height, unless it is higher already.
    /// </summary>
    /// <param name="column">Its number from the west.</param>
    /// <param name="row">Its number from the south.</param>
    /// <param name="height">The height.</param>
    private void Raise(
        int column,
        int row,
        float height
    )
    {
        int place = (row * Places) + column;
        _tops[place] = Math.Max(
            _tops[place],
            height
        );
    }

    /// <summary>
    /// Returns the number of the place at a distance from the middle.
    /// </summary>
    /// <param name="distance">The distance, in cells.</param>
    private int PlaceOf(float distance)
    {
        return Math.Clamp(
            (int)((distance + Radius) / (2f * Radius) * Places),
            0,
            Places - 1
        );
    }
}
