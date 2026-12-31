using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// Models what the kinds of pieces have besides belts, rails, and gates: plates, round bases, baskets, and signs.
/// </summary>
public static class PieceParts
{
    /// <summary>
    /// Height of the top of a plate. It is a little above the belt, so their surfaces don't flicker.
    /// </summary>
    private const float PlateTop = BeltSizes.Surface + 0.003f;

    /// <summary>
    /// Height of the ring on the edge of a round base. It is a little above the rails that run in under it.
    /// </summary>
    private const float EdgeTop = BeltSizes.RailTop + 0.005f;

    /// <summary>
    /// How thick signs are.
    /// </summary>
    private const float SignDepth = 0.012f;

    /// <summary>
    /// Number of straws around a basket. Every second one stands out.
    /// </summary>
    private const int Straws = 28;

    /// <summary>
    /// Number of rows of straw from the floor of a basket to its rim.
    /// </summary>
    private const int StrawRows = 6;

    /// <summary>
    /// How far straws stand out and in, in cells.
    /// </summary>
    private const float StrawDepth = 0.011f;

    /// <summary>
    /// The inner side of the arms that lift a basket, across from the middle. The rim just fits between them.
    /// </summary>
    private const float ArmsAt = 0.386f;

    /// <summary>
    /// Height at which the arms hold the basket.
    /// </summary>
    private const float GripHeight = 0.315f;

    /// <summary>
    /// Returns the parts of a piece that never move.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="look">The number of its look.</param>
    public static IEnumerable<PiecePart> Fixed(
        BeltKind kind,
        int look
    )
    {
        return kind switch
        {
            BeltKind.RotatingGrabber => new[]
            {
                Part(
                    PartColor.Plate,
                    Plate()
                ),
                Part(
                    PartColor.Housing,
                    new MeshData().Lathe(
                        (0.255f, PlateTop),
                        (0.245f, ItemPath.TurntableTop),
                        (0f, ItemPath.TurntableTop)
                    )
                ),
                Part(
                    PartColor.Sign,
                    ExitMark(PieceLooks.Exit(
                        kind,
                        look
                    ))
                ),
            },
            BeltKind.Sorter => new[]
            {
                Part(
                    PartColor.Frame,
                    Plate()
                ),
                Part(
                    PartColor.Plate,
                    new MeshData().Lathe(
                        (0.152f, PlateTop),
                        (0.152f, PlateTop + 0.003f),
                        (0f, PlateTop + 0.003f)
                    )
                ),
                Part(
                    PartColor.Housing,
                    Posts(0.32f).Lathe(
                        (0.2f, PlateTop),
                        (0.195f, PlateTop + 0.006f),
                        (0.155f, PlateTop + 0.006f),
                        (0.15f, PlateTop)
                    )
                ),
            },
            BeltKind.RoundRobin => new[]
            {
                Base(),
                Part(
                    PartColor.Housing,
                    Edge()
                ),
                FrontMark(),
            },
            BeltKind.Stacker => new[]
            {
                Base(),
                Part(
                    PartColor.Housing,
                    Hinge(Edge())
                ),
                FrontMark(),
            },
            BeltKind.Teleporter => new[]
            {
                Base(),
                Part(
                    PartColor.Housing,
                    Edge()
                ),
            },
            BeltKind.Splitter => CraneParts.Mast(),
            _ => Array.Empty<PiecePart>(),
        };
    }

    /// <summary>
    /// Returns the ring and the disc on a teleporter that light up while it has another end.
    /// </summary>
    public static MeshData Pad()
    {
        return new MeshData().Lathe(
            (0.345f, BeltSizes.HubTop),
            (0.33f, ItemPath.HubItems),
            (0.255f, ItemPath.HubItems),
            (0.24f, BeltSizes.HubTop)
        ).Lathe(
            (0.13f, BeltSizes.HubTop),
            (0.12f, ItemPath.HubItems),
            (0f, ItemPath.HubItems)
        );
    }

    /// <summary>
    /// Returns the parts of a stacker's basket and of the arms that lift it, with the hinge they turn around at the
    /// origin. The colors are the same for every shape.
    /// </summary>
    /// <param name="shape">The shape of the stacker. The wall is lower where belts lead in.</param>
    public static IEnumerable<PiecePart> Basket(PieceShape shape)
    {
        IReadOnlyList<int> openings = PieceShaper.OpenSides(shape);
        return new[]
        {
            Part(
                PartColor.Straw,
                Inside(
                    Weave(
                        0,
                        openings
                    ),
                    openings
                )
            ),
            Part(
                PartColor.DarkStraw,
                Weave(
                    1,
                    openings
                )
            ),
            Part(
                PartColor.Housing,
                Rim(openings)
            ),
            Part(
                PartColor.Plate,
                Arms()
            ),
        };
    }

    /// <summary>
    /// Models an arrow on a round robin that points from the front to the middle. Turned copies are for the sides that
    /// belts come from.
    /// </summary>
    public static MeshData TurnArrow()
    {
        return Arrow(
            BeltSizes.HubTop,
            new Vector2(
                0f,
                0.355f
            ),
            new Vector2(
                0f,
                0.085f
            ),
            0.055f,
            0.135f
        );
    }

    /// <summary>
    /// Models an arrow that lies on a surface.
    /// </summary>
    /// <param name="floor">Height of the surface.</param>
    /// <param name="from">Its end, seen from above.</param>
    /// <param name="to">Its tip, seen from above.</param>
    /// <param name="halfStem">Half the width of its stem.</param>
    /// <param name="halfHead">Half the width of its head, which is as long as that.</param>
    private static MeshData Arrow(
        float floor,
        Vector2 from,
        Vector2 to,
        float halfStem,
        float halfHead
    )
    {
        Vector2 along = Vector2.Normalize(to - from);
        var across = new Vector2(
            along.Y,
            -along.X
        );
        Vector2 neck = to - (along * halfHead);
        return new MeshData().Band(
            floor,
            floor + SignDepth,
            (from - (across * halfStem), from + (across * halfStem)),
            (neck - (across * halfStem), neck + (across * halfStem))
        ).Band(
            floor,
            floor + SignDepth,
            (neck - (across * halfHead), neck + (across * halfHead)),
            (to, to)
        );
    }

    /// <summary>
    /// Models the small white mark on the turntable of a rotating grabber that shows its exit.
    /// </summary>
    /// <param name="exit">The side of the exit, left or right.</param>
    private static MeshData ExitMark(Side exit)
    {
        const float Half = 0.045f;
        float hand = exit == Side.Left ? -1f : 1f;
        var tip = new Vector2(
            hand * 0.23f,
            0f
        );
        return new MeshData().Band(
            ItemPath.TurntableTop,
            ItemPath.TurntableTop + 0.007f,
            (new Vector2(
                hand * 0.185f,
                -Half
            ), new Vector2(
                hand * 0.185f,
                Half
            )),
            (tip, tip)
        );
    }

    /// <summary>
    /// Models the square plate between the belts of a piece.
    /// </summary>
    private static MeshData Plate()
    {
        return new MeshData().Box(
            new Vector3(
                -BeltSizes.HalfBelt,
                BeltSizes.Axle,
                -BeltSizes.HalfBelt
            ),
            new Vector3(
                BeltSizes.HalfBelt,
                PlateTop,
                BeltSizes.HalfBelt
            ),
            0.003f
        );
    }

    /// <summary>
    /// Models the base of a round piece.
    /// </summary>
    private static PiecePart Base()
    {
        return Part(
            PartColor.Frame,
            new MeshData().Lathe(
                (BeltSizes.HubRadius, 0f),
                (BeltSizes.HubRadius, BeltSizes.HubTop - 0.01f),
                (BeltSizes.HubRadius - 0.01f, BeltSizes.HubTop),
                (0f, BeltSizes.HubTop)
            )
        );
    }

    /// <summary>
    /// Models the colored ring on the edge of a round base.
    /// </summary>
    private static MeshData Edge()
    {
        return new MeshData().Lathe(
            (BeltSizes.HubRadius - 0.003f, BeltSizes.HubTop - 0.005f),
            (BeltSizes.HubRadius - 0.003f, ItemPath.HubItems - 0.005f),
            (BeltSizes.HubRadius - 0.013f, EdgeTop),
            (0.385f, EdgeTop),
            (0.375f, BeltSizes.HubTop)
        );
    }

    /// <summary>
    /// Models the white mark on that ring that shows the front.
    /// </summary>
    private static PiecePart FrontMark()
    {
        return Part(
            PartColor.Sign,
            new MeshData().Band(
                EdgeTop,
                EdgeTop + 0.007f,
                Row(
                    0f,
                    0.39f,
                    0.075f
                ),
                Row(
                    0f,
                    0.447f,
                    0f
                )
            )
        );
    }

    /// <summary>
    /// Adds the two posts and the bar between them that the arms of a basket turn around.
    /// </summary>
    /// <param name="mesh">The model to add them to.</param>
    private static MeshData Hinge(MeshData mesh)
    {
        const float HalfWidth = 0.462f;
        const float Half = 0.026f;
        foreach (float hand in new[] { -1f, 1f })
        {
            mesh.Box(
                new Vector3(
                    (hand * HalfWidth) - Half,
                    0f,
                    BasketFlip.HingeAt - Half
                ),
                new Vector3(
                    (hand * HalfWidth) + Half,
                    BasketFlip.HingeHeight + Half,
                    BasketFlip.HingeAt + Half
                ),
                0.008f
            );
        }

        return mesh.Box(
            new Vector3(
                -HalfWidth,
                BasketFlip.HingeHeight - 0.012f,
                BasketFlip.HingeAt - 0.012f
            ),
            new Vector3(
                HalfWidth,
                BasketFlip.HingeHeight + 0.012f,
                BasketFlip.HingeAt + 0.012f
            ),
            0.004f
        );
    }

    /// <summary>
    /// Models every second field of the woven wall of a basket.
    /// </summary>
    /// <param name="odd">0 or 1 for one half of the fields or the other.</param>
    /// <param name="openings">The sides where the wall is lower.</param>
    private static MeshData Weave(
        int odd,
        IReadOnlyList<int> openings
    )
    {
        MeshData mesh = FromHinge();
        Vector3 At(
            int straw,
            int row
        )
        {
            float share = BasketFlip.WallAt(
                360f * straw / Straws,
                openings
            ) * row / StrawRows;
            float depth = row == StrawRows ? 0f : (straw + row) % 2 == 0 ? StrawDepth : -StrawDepth;
            float radius = BasketFlip.RadiusAt(share) + depth;
            (float x, float z) = MathF.SinCos(2f * MathF.PI * straw / Straws);
            return new Vector3(
                x * radius,
                BasketFlip.HeightAt(share),
                z * radius
            );
        }

        for (int row = 0; row < StrawRows; row++)
        {
            for (int straw = (row + odd) % 2; straw < Straws; straw += 2)
            {
                Vector3[] corners =
                {
                    At(
                        straw,
                        row
                    ),
                    At(
                        straw,
                        row + 1
                    ),
                    At(
                        straw + 1,
                        row + 1
                    ),
                    At(
                        straw + 1,
                        row
                    ),
                };
                Vector3 normal = Vector3.Normalize(Vector3.Cross(
                    corners[2] - corners[0],
                    corners[3] - corners[1]
                ));
                mesh.AddFlat(
                    Vector3.Dot(
                        normal,
                        corners[0] with { Y = 0f }
                    ) > 0f ? normal : -normal,
                    corners
                );
            }
        }

        return mesh;
    }

    /// <summary>
    /// Adds the inside of a basket, its floor, and its underside.
    /// </summary>
    /// <param name="mesh">The model to add them to.</param>
    /// <param name="openings">The sides where the wall is lower.</param>
    private static MeshData Inside(
        MeshData mesh,
        IReadOnlyList<int> openings
    )
    {
        const float Thickness = 0.025f;
        return mesh.Around(
            Straws,
            straw =>
            {
                float wall = BasketFlip.WallAt(
                    360f * straw / Straws,
                    openings
                );
                return new[]
                {
                    (BasketFlip.RadiusAt(wall) - Thickness, BasketFlip.HeightAt(wall)),
                    (BasketFlip.RadiusAt(0f) - Thickness, BasketFlip.Floor),
                    (0f, BasketFlip.Floor),
                };
            }
        ).Lathe(
            (0f, BasketFlip.HeightAt(0f)),
            (BasketFlip.RadiusAt(0f), BasketFlip.HeightAt(0f))
        );
    }

    /// <summary>
    /// Models the thick rim of a basket.
    /// </summary>
    /// <param name="openings">The sides where the wall is lower.</param>
    private static MeshData Rim(IReadOnlyList<int> openings)
    {
        const float Thickness = 0.026f;
        const int Steps = 8;
        const int Around = 2 * Straws;
        return FromHinge().Around(
            Around,
            place =>
            {
                float wall = BasketFlip.WallAt(
                    360f * place / Around,
                    openings
                );
                return Enumerable.Range(
                    0,
                    Steps + 1
                ).Select(step =>
                {
                    (float up, float outwards) = MathF.SinCos(2f * MathF.PI * step / Steps);
                    return (
                        BasketFlip.RadiusAt(wall) - (Thickness / 2f) + (outwards * Thickness),
                        BasketFlip.HeightAt(wall) + (up * Thickness)
                    );
                }).ToArray();
            }
        );
    }

    /// <summary>
    /// Models the two arms that lift a basket, and the hoop around it that they hold.
    /// </summary>
    private static MeshData Arms()
    {
        const float Width = 0.028f;
        const float Half = 0.021f;
        const float HalfHoop = 0.018f;
        var hinge = new Vector2(
            BasketFlip.HingeAt,
            BasketFlip.HingeHeight
        );
        var elbow = new Vector2(
            0.19f,
            0.478f
        );
        var grip = new Vector2(
            0f,
            GripHeight
        );
        float hoop = BasketFlip.RadiusAt((GripHeight - BasketFlip.HeightAt(0f)) / (BasketFlip.HeightAt(1f) - BasketFlip.HeightAt(0f)));
        MeshData mesh = FromHinge().Lathe(
            (hoop - 0.02f, GripHeight - HalfHoop),
            (hoop + 0.016f, GripHeight - HalfHoop),
            (hoop + 0.022f, GripHeight + HalfHoop),
            (hoop - 0.02f, GripHeight + HalfHoop)
        );
        foreach (float hand in new[] { -1f, 1f })
        {
            void Add(
                float inside,
                float outside,
                Vector2[] outline
            )
            {
                mesh.Slab(
                    Math.Min(
                        hand * inside,
                        hand * outside
                    ),
                    Math.Max(
                        hand * inside,
                        hand * outside
                    ),
                    outline
                );
            }

            Add(
                ArmsAt,
                ArmsAt + Width,
                Bar(
                    hinge,
                    elbow,
                    Half
                )
            );
            Add(
                ArmsAt,
                ArmsAt + Width,
                Bar(
                    elbow,
                    grip,
                    Half
                )
            );
            Add(
                ArmsAt - 0.004f,
                ArmsAt + Width + 0.006f,
                Disc(
                    hinge,
                    0.036f
                )
            );
            Add(
                ArmsAt - 0.002f,
                ArmsAt + Width + 0.002f,
                Disc(
                    elbow,
                    0.026f
                )
            );
            Add(
                hoop,
                ArmsAt + Width + 0.006f,
                Disc(
                    grip,
                    0.04f
                )
            );
        }

        return mesh;
    }

    /// <summary>
    /// Returns the outline of a straight bar between two points.
    /// </summary>
    /// <param name="from">One point.</param>
    /// <param name="to">The other point.</param>
    /// <param name="half">Half its width.</param>
    private static Vector2[] Bar(
        Vector2 from,
        Vector2 to,
        float half
    )
    {
        Vector2 along = Vector2.Normalize(to - from);
        Vector2 across = new Vector2(
            along.Y,
            -along.X
        ) * half;
        return new[] { from - across, from + across, to + across, to - across };
    }

    /// <summary>
    /// Returns the outline of a disc.
    /// </summary>
    /// <param name="middle">Its middle.</param>
    /// <param name="radius">Its radius.</param>
    private static Vector2[] Disc(
        Vector2 middle,
        float radius
    )
    {
        const int Steps = 12;
        return Enumerable.Range(
            0,
            Steps
        ).Select(step =>
        {
            (float y, float x) = MathF.SinCos(2f * MathF.PI * step / Steps);
            return middle + (new Vector2(
                x,
                y
            ) * radius);
        }).ToArray();
    }

    /// <summary>
    /// Returns an empty model for a part of a basket. Its origin is the hinge, but it is built around the middle of the
    /// piece.
    /// </summary>
    private static MeshData FromHinge()
    {
        return new MeshData().Moved(new Vector3(
            0f,
            -BasketFlip.HingeHeight,
            -BasketFlip.HingeAt
        ));
    }

    /// <summary>
    /// Returns a model with a post in each corner of the cell.
    /// </summary>
    /// <param name="height">Height of the posts.</param>
    private static MeshData Posts(float height)
    {
        const float Middle = 0.405f;
        const float Half = 0.045f;
        var mesh = new MeshData();
        foreach (float x in new[] { -Middle, Middle })
        {
            foreach (float z in new[] { -Middle, Middle })
            {
                mesh.Box(
                    new Vector3(
                        x - Half,
                        0f,
                        z - Half
                    ),
                    new Vector3(
                        x + Half,
                        height,
                        z + Half
                    ),
                    0.018f
                );
            }
        }

        return mesh;
    }

    /// <summary>
    /// Returns the two ends of a line across a sign.
    /// </summary>
    /// <param name="middle">Its middle, to the right.</param>
    /// <param name="ahead">How far ahead it is.</param>
    /// <param name="half">Half its length.</param>
    private static (Vector2 Left, Vector2 Right) Row(
        float middle,
        float ahead,
        float half
    )
    {
        return (new Vector2(
            middle - half,
            ahead
        ), new Vector2(
            middle + half,
            ahead
        ));
    }

    /// <summary>
    /// Returns a model with its color.
    /// </summary>
    /// <param name="color">The color.</param>
    /// <param name="model">The model.</param>
    private static PiecePart Part(
        PartColor color,
        MeshData model
    )
    {
        return new PiecePart
        {
            Color = color,
            Model = model,
        };
    }
}
