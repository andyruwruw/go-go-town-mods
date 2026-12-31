using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The surface of a model: corners, and the triangles between them. Triangles run clockwise as seen from outside, like
/// Unity wants them.
/// </summary>
public sealed class MeshData
{
    /// <summary>
    /// The smallest triangle worth drawing, as the length of its cross product.
    /// </summary>
    private const float Smallest = 1e-7f;

    /// <summary>
    /// Number of flat faces around something round.
    /// </summary>
    private const int RoundSteps = 32;

    /// <summary>
    /// The turn of what is added next.
    /// </summary>
    private Quaternion _turn = Quaternion.Identity;

    /// <summary>
    /// The offset of what is added next, after its turn.
    /// </summary>
    private Vector3 _offset;

    /// <summary>
    /// The corners.
    /// </summary>
    public List<MeshVertex> Vertices { get; } = new();

    /// <summary>
    /// The numbers of the corners of each triangle.
    /// </summary>
    public List<int> Triangles { get; } = new();

    /// <summary>
    /// Turns everything that is added from now on, and returns this model.
    /// </summary>
    /// <param name="turns">Quarter turns to the right, seen from above.</param>
    public MeshData Turned(int turns)
    {
        _turn = Quaternion.CreateFromAxisAngle(
            Vector3.UnitY,
            turns * MathF.PI / 2f
        );
        return this;
    }

    /// <summary>
    /// Moves everything that is added from now on, and returns this model.
    /// </summary>
    /// <param name="offset">The offset.</param>
    public MeshData Moved(Vector3 offset)
    {
        _offset = offset;
        return this;
    }

    /// <summary>
    /// Adds a flat or slightly bent surface between corners that follow each other around it, in either direction.
    /// </summary>
    /// <param name="corners">Three or more corners.</param>
    public void Add(params MeshVertex[] corners)
    {
        int first = Vertices.Count;
        foreach (MeshVertex corner in corners)
        {
            Vertices.Add(new MeshVertex(
                Vector3.Transform(
                    corner.Position,
                    _turn
                ) + _offset,
                Vector3.Normalize(Vector3.Transform(
                    corner.Normal,
                    _turn
                )),
                corner.Texture
            ));
        }

        for (int i = 2; i < corners.Length; i++)
        {
            AddTriangle(
                first,
                first + i - 1,
                first + i
            );
        }
    }

    /// <summary>
    /// Adds a flat surface that faces one way.
    /// </summary>
    /// <param name="normal">The direction it faces.</param>
    /// <param name="corners">Its corners in order, in either direction.</param>
    public void AddFlat(
        Vector3 normal,
        params Vector3[] corners
    )
    {
        Add(Array.ConvertAll(
            corners,
            corner => new MeshVertex(
                corner,
                normal,
                Vector2.Zero
            )
        ));
    }

    /// <summary>
    /// Adds a box with slanted edges, and returns this model.
    /// </summary>
    /// <param name="min">The corner with the lowest coordinates.</param>
    /// <param name="max">The corner with the highest coordinates.</param>
    /// <param name="slant">How much of each edge is cut off.</param>
    public MeshData Box(
        Vector3 min,
        Vector3 max,
        float slant
    )
    {
        Vector3 middle = (min + max) / 2f;
        Vector3 half = (max - min) / 2f;
        Vector3[] axes = { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ };
        float[] ends = { -1f, 1f };

        // The point of a corner on the face across an axis.
        Vector3 Point(
            int axis,
            Vector3 corner
        )
        {
            return middle + (corner * (half - ((Vector3.One - axes[axis]) * slant)));
        }

        for (int a = 0; a < axes.Length; a++)
        {
            int b = (a + 1) % axes.Length;
            int c = (a + 2) % axes.Length;
            foreach (float end in ends)
            {
                Vector3 face = axes[a] * end;
                AddFlat(
                    face,
                    Point(
                        a,
                        face - axes[b] - axes[c]
                    ),
                    Point(
                        a,
                        face + axes[b] - axes[c]
                    ),
                    Point(
                        a,
                        face + axes[b] + axes[c]
                    ),
                    Point(
                        a,
                        face - axes[b] + axes[c]
                    )
                );
                foreach (float other in ends)
                {
                    Vector3 edge = face + (axes[b] * other);
                    AddFlat(
                        edge,
                        Point(
                            a,
                            edge - axes[c]
                        ),
                        Point(
                            a,
                            edge + axes[c]
                        ),
                        Point(
                            b,
                            edge + axes[c]
                        ),
                        Point(
                            b,
                            edge - axes[c]
                        )
                    );
                }
            }
        }

        foreach (float x in ends)
        {
            foreach (float y in ends)
            {
                foreach (float z in ends)
                {
                    var corner = new Vector3(
                        x,
                        y,
                        z
                    );
                    AddFlat(
                        corner,
                        Point(
                            0,
                            corner
                        ),
                        Point(
                            1,
                            corner
                        ),
                        Point(
                            2,
                            corner
                        )
                    );
                }
            }
        }

        return this;
    }

    /// <summary>
    /// Adds a round body around the vertical axis, and returns this model. It is smooth around the axis, with an edge
    /// at each point of its outline.
    /// </summary>
    /// <param name="outline">
    /// The radius and height of each point. The outside is to the right of the way: up the outside, then in over the
    /// top.
    /// </param>
    public MeshData Lathe(params (float Radius, float Height)[] outline)
    {
        return Around(
            RoundSteps,
            _ => outline
        );
    }

    /// <summary>
    /// Adds a body around the vertical axis whose outline can change on the way around, and returns this model.
    /// </summary>
    /// <param name="steps">Number of flat faces around it.</param>
    /// <param name="outlineAt">
    /// Returns the outline at a step, like for <see cref="Lathe"/>. Steps start at the front and go to the right. All
    /// outlines have the same number of points.
    /// </param>
    public MeshData Around(
        int steps,
        Func<int, (float Radius, float Height)[]> outlineAt
    )
    {
        (float Radius, float Height)[][] outlines = Enumerable.Range(
            0,
            steps
        ).Select(outlineAt).ToArray();
        for (int row = 1; row < outlines[0].Length; row++)
        {
            MeshVertex Vertex(
                int end,
                int step
            )
            {
                (float Radius, float Height)[] outline = outlines[step % steps];
                (float Radius, float Height) from = outline[row - 1];
                (float Radius, float Height) to = outline[row];
                (float Radius, float Height) point = outline[end];
                Vector2 normal = Vector2.Normalize(new Vector2(
                    to.Height - from.Height,
                    from.Radius - to.Radius
                ));
                (float x, float z) = MathF.SinCos(2f * MathF.PI * (step % steps) / steps);
                return new MeshVertex(
                    new Vector3(
                        x * point.Radius,
                        point.Height,
                        z * point.Radius
                    ),
                    new Vector3(
                        x * normal.X,
                        normal.Y,
                        z * normal.X
                    ),
                    Vector2.Zero
                );
            }

            for (int step = 0; step < steps; step++)
            {
                Add(
                    Vertex(
                        row - 1,
                        step
                    ),
                    Vertex(
                        row,
                        step
                    ),
                    Vertex(
                        row,
                        step + 1
                    ),
                    Vertex(
                        row - 1,
                        step + 1
                    )
                );
            }
        }

        return this;
    }

    /// <summary>
    /// Adds an upright slab with the same outline on its left and right side, and returns this model.
    /// </summary>
    /// <param name="left">Its left side, across.</param>
    /// <param name="right">Its right side, across.</param>
    /// <param name="outline">Its corners in order, as places ahead and heights. It bends outwards everywhere.</param>
    public MeshData Slab(
        float left,
        float right,
        params Vector2[] outline
    )
    {
        Vector3 At(
            float across,
            int corner
        )
        {
            Vector2 point = outline[corner % outline.Length];
            return new Vector3(
                across,
                point.Y,
                point.X
            );
        }

        int[] corners = Enumerable.Range(
            0,
            outline.Length
        ).ToArray();
        AddFlat(
            -Vector3.UnitX,
            corners.Select(corner => At(
                left,
                corner
            )).ToArray()
        );
        AddFlat(
            Vector3.UnitX,
            corners.Select(corner => At(
                right,
                corner
            )).ToArray()
        );
        Vector3 middle = corners.Aggregate(
            Vector3.Zero,
            (sum, corner) => sum + At(
                left,
                corner
            )
        ) / outline.Length;
        foreach (int corner in corners)
        {
            Vector3 from = At(
                left,
                corner
            );
            Vector3 to = At(
                left,
                corner + 1
            );
            Vector3 normal = Vector3.Normalize(Vector3.Cross(
                to - from,
                Vector3.UnitX
            ));
            AddFlat(
                Vector3.Dot(
                    normal,
                    from - middle
                ) > 0f ? normal : -normal,
                from,
                to,
                At(
                    right,
                    corner + 1
                ),
                At(
                    right,
                    corner
                )
            );
        }

        return this;
    }

    /// <summary>
    /// Adds a flat band that lies on a surface, such as a part of an arrow, and returns this model.
    /// </summary>
    /// <param name="bottom">Height of its underside, which is left out.</param>
    /// <param name="top">Height of its top.</param>
    /// <param name="rows">Its left and right edge from one end to the other, seen from above.</param>
    public MeshData Band(
        float bottom,
        float top,
        params (Vector2 Left, Vector2 Right)[] rows
    )
    {
        static Vector3 At(
            Vector2 point,
            float height
        )
        {
            return new Vector3(
                point.X,
                height,
                point.Y
            );
        }

        void Edge(
            Vector2 from,
            Vector2 to,
            Vector2 inside
        )
        {
            Vector2 along = to - from;
            if (along.Length() < Smallest)
            {
                return;
            }

            Vector2 normal = Vector2.Normalize(new Vector2(
                along.Y,
                -along.X
            ));
            AddFlat(
                At(
                    Vector2.Dot(
                        normal,
                        from - inside
                    ) > 0f ? normal : -normal,
                    0f
                ),
                At(
                    from,
                    bottom
                ),
                At(
                    from,
                    top
                ),
                At(
                    to,
                    top
                ),
                At(
                    to,
                    bottom
                )
            );
        }

        for (int i = 1; i < rows.Length; i++)
        {
            (Vector2 Left, Vector2 Right) from = rows[i - 1];
            (Vector2 Left, Vector2 Right) to = rows[i];
            Vector2 middle = (from.Left + from.Right + to.Left + to.Right) / 4f;
            AddFlat(
                Vector3.UnitY,
                At(
                    from.Left,
                    top
                ),
                At(
                    to.Left,
                    top
                ),
                At(
                    to.Right,
                    top
                ),
                At(
                    from.Right,
                    top
                )
            );
            Edge(
                from.Left,
                to.Left,
                middle
            );
            Edge(
                from.Right,
                to.Right,
                middle
            );
            if (i == 1)
            {
                Edge(
                    from.Left,
                    from.Right,
                    middle
                );
            }

            if (i == rows.Length - 1)
            {
                Edge(
                    to.Left,
                    to.Right,
                    middle
                );
            }
        }

        return this;
    }

    /// <summary>
    /// Adds a triangle that faces the way its corners do, unless it is too small to see.
    /// </summary>
    /// <param name="a">The number of the first corner.</param>
    /// <param name="b">The number of the second corner.</param>
    /// <param name="c">The number of the third corner.</param>
    private void AddTriangle(
        int a,
        int b,
        int c
    )
    {
        Vector3 across = Vector3.Cross(
            Vertices[b].Position - Vertices[a].Position,
            Vertices[c].Position - Vertices[a].Position
        );
        if (across.Length() < Smallest)
        {
            return;
        }

        bool isFacingOut = Vector3.Dot(
            across,
            Vertices[a].Normal + Vertices[b].Normal + Vertices[c].Normal
        ) > 0f;
        Triangles.AddRange(isFacingOut ? new[] { a, b, c } : new[] { a, c, b });
    }
}
