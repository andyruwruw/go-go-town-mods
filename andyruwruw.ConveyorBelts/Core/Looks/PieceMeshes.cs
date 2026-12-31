using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// Models the parts of the pieces. All of them are in cells, with the middle of the piece at the origin.
/// </summary>
public static class PieceMeshes
{
    /// <summary>
    /// How many flat parts the round end of a belt or rail has.
    /// </summary>
    private const int EndSteps = 10;

    /// <summary>
    /// How much of the edges of rails is cut off, in cells.
    /// </summary>
    private const float RailSlant = 0.012f;

    /// <summary>
    /// How much of the edges of gates and posts is cut off, in cells.
    /// </summary>
    private const float GateSlant = 0.018f;

    /// <summary>
    /// How far a belt goes into a building's wall, so no gap shows, in cells.
    /// </summary>
    private const float Sunk = 0.03f;

    /// <summary>
    /// How much farther than the belt its rails go in under the edge of a round base, in cells.
    /// </summary>
    private const float UnderEdge = 0.045f;

    /// <summary>
    /// The size of the caps on the axles, in cells.
    /// </summary>
    private const float CapRadius = 0.045f;

    /// <summary>
    /// How far the caps on the axles stand out, in cells.
    /// </summary>
    private const float CapDepth = 0.012f;

    /// <summary>
    /// Start of the slide of a round piece: below the edge of its base, in cells from its middle.
    /// </summary>
    private const float SlideStart = 0.3f;

    /// <summary>
    /// The sides with a belt that runs across the piece.
    /// </summary>
    private static readonly int[] AcrossSides = { 1, 3 };

    /// <summary>
    /// Left and right of a rail or gate.
    /// </summary>
    private static readonly float[] Hands = { -1f, 1f };

    /// <summary>
    /// Models the moving belt, or returns null for a piece without one. Its texture repeats once per cell and points
    /// where the items go.
    /// </summary>
    /// <param name="shape">The shape of the piece.</param>
    /// <param name="middle">Its middle.</param>
    public static MeshData Belt(
        PieceShape shape,
        PieceMiddle middle
    )
    {
        if (middle == PieceMiddle.Round)
        {
            return null;
        }

        var mesh = new MeshData();
        foreach (int half in new[] { 0, 2 }.Where(half => middle == PieceMiddle.Belt || shape[half].HasBelt))
        {
            AddBelt(
                mesh.Turned(half),
                shape[half],
                middle == PieceMiddle.Belt ? 0f : BeltSizes.HalfBelt,
                half == 0 ? 1f : -1f
            );
        }

        foreach (int side in AcrossSides.Where(side => shape[side].HasBelt))
        {
            AddBelt(
                mesh.Turned(side),
                shape[side],
                BeltSizes.HalfBelt,
                1f
            );
        }

        return mesh;
    }

    /// <summary>
    /// Models the rails along the belt. A round piece has slides with rails instead, where it builds the way over to a
    /// building or another piece.
    /// </summary>
    /// <param name="shape">The shape of the piece.</param>
    /// <param name="middle">Its middle.</param>
    public static MeshData Rails(
        PieceShape shape,
        PieceMiddle middle
    )
    {
        var mesh = new MeshData();
        if (middle == PieceMiddle.Round)
        {
            for (int side = 0; side < DirectionMath.Count; side++)
            {
                if (shape[side].HasBelt)
                {
                    AddSlide(
                        mesh.Turned(side),
                        shape[side]
                    );
                }
            }

            return mesh;
        }

        foreach (int half in new[] { 0, 2 })
        {
            mesh.Turned(half);
            foreach (float hand in Hands)
            {
                bool isOpen = shape[half + (hand > 0f ? 1 : 3)].End != SideEnd.Closed;
                AddRail(
                    mesh,
                    shape[half],
                    hand,
                    isOpen ? BeltSizes.HalfBelt : 0f
                );
            }

            if (shape[half].End == SideEnd.Closed)
            {
                mesh.Box(
                    new Vector3(
                        -BeltSizes.HalfRails,
                        0f,
                        BeltSizes.HalfBelt
                    ),
                    new Vector3(
                        BeltSizes.HalfRails,
                        BeltSizes.RailTop,
                        BeltSizes.HalfRails
                    ),
                    RailSlant
                );
            }
        }

        foreach (int side in AcrossSides.Where(side => shape[side].HasBelt))
        {
            mesh.Turned(side);
            foreach (float hand in Hands)
            {
                AddRail(
                    mesh,
                    shape[side],
                    hand,
                    BeltSizes.HalfRails
                );
            }
        }

        return mesh;
    }

    /// <summary>
    /// Models what a lifted piece stands on, from its underside down to the floor.
    /// </summary>
    /// <param name="shape">The shape of the piece.</param>
    /// <param name="height">How far the piece is above the floor.</param>
    /// <param name="middle">Its middle.</param>
    public static MeshData Stand(
        PieceShape shape,
        float height,
        PieceMiddle middle
    )
    {
        const float HalfWidth = BeltSizes.HalfRails - 0.02f;
        bool isRound = middle == PieceMiddle.Round;
        var mesh = new MeshData();
        if (isRound)
        {
            mesh.Lathe(
                (BeltSizes.HubRadius - 0.03f, -height - Sunk),
                (BeltSizes.HubRadius - 0.03f, Sunk),
                (0f, Sunk)
            );
        }

        for (int turns = 0; turns < DirectionMath.Count; turns++)
        {
            SideShape side = shape[turns];
            bool isAcross = isRound || AcrossSides.Contains(turns);
            if (isAcross && !side.HasBelt)
            {
                continue;
            }

            mesh.Turned(turns).Box(
                new Vector3(
                    -HalfWidth,
                    -height - Sunk,
                    isAcross ? HalfWidth : 0f
                ),
                new Vector3(
                    HalfWidth,
                    Sunk,
                    side.End == SideEnd.Round ? side.Reach - BeltSizes.RailRadius : Math.Min(
                        side.Reach,
                        BeltSizes.StraightReach
                    )
                ),
                0f
            );
        }

        return mesh;
    }

    /// <summary>
    /// Models a gate. Its outer edge is at the origin, and the piece is behind it, at -Z.
    /// </summary>
    public static MeshData Gate()
    {
        var mesh = new MeshData();
        foreach (float hand in Hands)
        {
            AddBox(
                mesh,
                (hand * 0.35f, hand * BeltSizes.HalfGate),
                (0f, BeltSizes.GateBottom + 0.02f),
                (-BeltSizes.GateDepth, 0f)
            );
        }

        AddBox(
            mesh,
            (-BeltSizes.HalfGate, BeltSizes.HalfGate),
            (BeltSizes.GateBottom, BeltSizes.GateTop),
            (-BeltSizes.GateDepth, 0f)
        );
        return mesh;
    }

    /// <summary>
    /// Models the parcel shown for an item without a model.
    /// </summary>
    /// <param name="height">Its height.</param>
    public static MeshData Parcel(float height)
    {
        return new MeshData().Box(
            new Vector3(
                -0.17f,
                0f,
                -0.17f
            ),
            new Vector3(
                0.17f,
                height,
                0.17f
            ),
            0.02f
        );
    }

    /// <summary>
    /// Adds a belt from the middle of a piece out to one side. It loops under when the side is round.
    /// </summary>
    /// <param name="mesh">The model to add it to, turned to the side.</param>
    /// <param name="side">The shape of the side.</param>
    /// <param name="from">Where the belt starts.</param>
    /// <param name="flow">1 when the items go out to the side, -1 when they come from there.</param>
    private static void AddBelt(
        MeshData mesh,
        SideShape side,
        float from,
        float flow
    )
    {
        float end = side.End switch
        {
            SideEnd.Closed => BeltSizes.HalfBelt,
            SideEnd.Round => side.Reach - BeltSizes.RailRadius,
            SideEnd.Building => side.Reach + Sunk,
            _ => side.Reach,
        };
        var rows = new List<(Vector3 Middle, Vector3 Normal, float Along)>
        {
            (new Vector3(
                0f,
                BeltSizes.Surface,
                from
            ), Vector3.UnitY, from),
            (new Vector3(
                0f,
                BeltSizes.Surface,
                end
            ), Vector3.UnitY, end),
        };
        for (int step = 1; side.End == SideEnd.Round && step <= EndSteps; step++)
        {
            float angle = MathF.PI * step / EndSteps;
            Vector3 outwards = Around(angle);
            rows.Add((
                new Vector3(
                    0f,
                    BeltSizes.Axle,
                    end
                ) + (outwards * BeltSizes.Roller),
                outwards,
                end + (angle * BeltSizes.Roller)
            ));
        }

        MeshVertex Vertex(
            int row,
            float hand
        )
        {
            // The texture is not mirrored on a belt that comes from the side.
            var texture = new Vector2(
                0.5f + (0.5f * hand * flow),
                0.5f + (rows[row].Along * flow)
            );
            return new MeshVertex(
                rows[row].Middle + (Vector3.UnitX * hand * BeltSizes.HalfBelt),
                rows[row].Normal,
                texture
            );
        }

        for (int row = 1; row < rows.Count; row++)
        {
            mesh.Add(
                Vertex(
                    row - 1,
                    -1f
                ),
                Vertex(
                    row,
                    -1f
                ),
                Vertex(
                    row,
                    1f
                ),
                Vertex(
                    row - 1,
                    1f
                )
            );
        }
    }

    /// <summary>
    /// Adds the slide from the base of a round piece out to one side: like a belt with rails, but it stands still.
    /// </summary>
    /// <param name="mesh">The model to add it to, turned to the side.</param>
    /// <param name="side">The shape of the side.</param>
    private static void AddSlide(
        MeshData mesh,
        SideShape side
    )
    {
        float end = side.End == SideEnd.Building ? side.Reach + Sunk : side.Reach;
        mesh.Band(
            0f,
            BeltSizes.Surface,
            (new Vector2(
                -BeltSizes.HalfBelt,
                SlideStart
            ), new Vector2(
                BeltSizes.HalfBelt,
                SlideStart
            )),
            (new Vector2(
                -BeltSizes.HalfBelt,
                end
            ), new Vector2(
                BeltSizes.HalfBelt,
                end
            ))
        );
        foreach (float hand in Hands)
        {
            AddRail(
                mesh,
                side,
                hand,
                SlideStart
            );
        }
    }

    /// <summary>
    /// Adds the rail on one side of a belt that runs out to a side.
    /// </summary>
    /// <param name="mesh">The model to add it to, turned to the side.</param>
    /// <param name="side">The shape of the side.</param>
    /// <param name="hand">-1 for the left rail, 1 for the right one.</param>
    /// <param name="from">Where the rail starts.</param>
    private static void AddRail(
        MeshData mesh,
        SideShape side,
        float hand,
        float from
    )
    {
        float end = side.End switch
        {
            SideEnd.Closed => BeltSizes.HalfBelt,
            SideEnd.Round => side.Reach - BeltSizes.RailRadius,
            SideEnd.Hub => side.Reach + UnderEdge,
            SideEnd.Joined => side.Reach - (BeltSizes.HalfRails - BeltSizes.HalfBelt),
            SideEnd.Building => side.Reach + Sunk,
            _ => side.Reach,
        };
        Vector3 right = Vector3.UnitX * hand;
        Vector3 inner = right * BeltSizes.HalfBelt;
        Vector3 outer = right * BeltSizes.HalfRails;
        Vector3 slant = right * RailSlant;
        float lower = BeltSizes.RailRadius - RailSlant;

        // The outline of the rail from its inner to its outer edge, as the place across and the distance from the axle.
        (Vector3 Across, float Distance)[] outline =
        {
            (inner, lower),
            (inner + slant, BeltSizes.RailRadius),
            (outer - slant, BeltSizes.RailRadius),
            (outer, lower),
        };
        Vector3[] tilts = { -right, Vector3.Zero, right };
        Vector3 start = new(
            0f,
            BeltSizes.Axle,
            from
        );
        Vector3 axle = new(
            0f,
            BeltSizes.Axle,
            end
        );
        var rows = new List<(Vector3 Middle, Vector3 Outwards)> { (start, Vector3.UnitY), (axle, Vector3.UnitY) };
        for (int step = 1; side.End == SideEnd.Round && step <= EndSteps; step++)
        {
            rows.Add((axle, Around(MathF.PI * step / EndSteps)));
        }

        for (int row = 1; row < rows.Count; row++)
        {
            for (int strip = 0; strip < tilts.Length; strip++)
            {
                MeshVertex Vertex(
                    (Vector3 Middle, Vector3 Outwards) at,
                    (Vector3 Across, float Distance) edge
                )
                {
                    return new MeshVertex(
                        at.Middle + edge.Across + (at.Outwards * edge.Distance),
                        Vector3.Normalize(at.Outwards + tilts[strip]),
                        Vector2.Zero
                    );
                }

                mesh.Add(
                    Vertex(
                        rows[row - 1],
                        outline[strip]
                    ),
                    Vertex(
                        rows[row],
                        outline[strip]
                    ),
                    Vertex(
                        rows[row],
                        outline[strip + 1]
                    ),
                    Vertex(
                        rows[row - 1],
                        outline[strip + 1]
                    )
                );
            }

            Vector3 before = rows[row - 1].Outwards * lower;
            Vector3 after = rows[row].Outwards * lower;
            foreach ((Vector3 across, Vector3 normal) in new[] { (inner, -right), (outer, right) })
            {
                if (row == 1)
                {
                    Vector3 down = -Vector3.UnitY * BeltSizes.Axle;
                    mesh.AddFlat(
                        normal,
                        start + across + down,
                        start + across + before,
                        axle + across + after,
                        axle + across + down
                    );
                }
                else
                {
                    mesh.AddFlat(
                        normal,
                        axle + across,
                        axle + across + before,
                        axle + across + after
                    );
                }
            }
        }

        if (from > 0f)
        {
            Vector3 floor = new(
                0f,
                0f,
                from
            );
            Vector3 top = new(
                0f,
                BeltSizes.RailTop,
                from
            );
            Vector3 drop = -Vector3.UnitY * RailSlant;
            mesh.AddFlat(
                -Vector3.UnitZ,
                floor + inner,
                top + inner + drop,
                top + inner + slant,
                top + outer - slant,
                top + outer + drop,
                floor + outer
            );
        }

        if (side.End == SideEnd.Round)
        {
            AddCap(
                mesh,
                axle + outer,
                right
            );
        }
    }

    /// <summary>
    /// Adds the cap on the end of an axle.
    /// </summary>
    /// <param name="mesh">The model to add it to.</param>
    /// <param name="middle">Where the axle comes out of the rail.</param>
    /// <param name="outwards">The direction the axle points in.</param>
    private static void AddCap(
        MeshData mesh,
        Vector3 middle,
        Vector3 outwards
    )
    {
        Vector3 top = middle + (outwards * CapDepth);
        for (int step = 0; step < 2 * EndSteps; step++)
        {
            Vector3 before = Around(MathF.PI * step / EndSteps);
            Vector3 after = Around(MathF.PI * (step + 1) / EndSteps);
            float inside = CapRadius - CapDepth;
            mesh.AddFlat(
                outwards,
                top,
                top + (before * inside),
                top + (after * inside)
            );
            mesh.Add(
                new MeshVertex(
                    top + (before * inside),
                    before + outwards,
                    Vector2.Zero
                ),
                new MeshVertex(
                    top + (after * inside),
                    after + outwards,
                    Vector2.Zero
                ),
                new MeshVertex(
                    middle + (after * CapRadius),
                    after + outwards,
                    Vector2.Zero
                ),
                new MeshVertex(
                    middle + (before * CapRadius),
                    before + outwards,
                    Vector2.Zero
                )
            );
        }
    }

    /// <summary>
    /// Adds a box with the slanted edges of gates and posts.
    /// </summary>
    /// <param name="mesh">The model to add it to.</param>
    /// <param name="x">Where it starts and ends from left to right, in either order.</param>
    /// <param name="y">Where it starts and ends from bottom to top.</param>
    /// <param name="z">Where it starts and ends from back to front, in either order.</param>
    private static void AddBox(
        MeshData mesh,
        (float From, float To) x,
        (float From, float To) y,
        (float From, float To) z
    )
    {
        var from = new Vector3(
            x.From,
            y.From,
            z.From
        );
        var to = new Vector3(
            x.To,
            y.To,
            z.To
        );
        mesh.Box(
            Vector3.Min(
                from,
                to
            ),
            Vector3.Max(
                from,
                to
            ),
            GateSlant
        );
    }

    /// <summary>
    /// Returns the direction away from an axle.
    /// </summary>
    /// <param name="angle">0 for up, a quarter turn for forward, half a turn for down, in radians.</param>
    private static Vector3 Around(float angle)
    {
        return new Vector3(
            0f,
            MathF.Cos(angle),
            MathF.Sin(angle)
        );
    }
}
