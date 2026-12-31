using System;
using System.Numerics;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// Paints the pictures of the pieces for the build menu: a frame in the color of the piece, with a sign for what it
/// does. Places in a picture go from -1 to 1, to the right and up.
/// </summary>
public static class PiecePicture
{
    /// <summary>
    /// Width and height of a picture, in pixels.
    /// </summary>
    public const int Size = 96;

    /// <summary>
    /// Every pixel is the average of this many places along each axis, which smooths the edges.
    /// </summary>
    private const int Samples = 3;

    /// <summary>
    /// How round the corners of the frame are.
    /// </summary>
    private const float Corner = 0.2f;

    /// <summary>
    /// The color of the inside of the frame.
    /// </summary>
    private static readonly Vector3 BeltColor = new(
        52f,
        56f,
        64f
    );

    /// <summary>
    /// The color of signs.
    /// </summary>
    private static readonly Vector3 SignColor = new(
        236f,
        239f,
        244f
    );

    /// <summary>
    /// The light color of straw.
    /// </summary>
    private static readonly Vector3 StrawColor = new(
        226f,
        180f,
        114f
    );

    /// <summary>
    /// The dark color of straw.
    /// </summary>
    private static readonly Vector3 DarkStrawColor = new(
        186f,
        136f,
        78f
    );

    /// <summary>
    /// Paints a picture and returns its pixels from the lower left, with four bytes each: red, green, blue, and alpha.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="look">The number of its look.</param>
    /// <param name="color">Red, green, and blue of its color, from 0 to 255.</param>
    public static byte[] Paint(
        BeltKind kind,
        int look,
        Vector3 color
    )
    {
        var picture = new byte[Size * Size * 4];
        for (int pixel = 0; pixel < Size * Size; pixel++)
        {
            Vector3 sum = Vector3.Zero;
            int covered = 0;
            for (int sample = 0; sample < Samples * Samples; sample++)
            {
                Vector3? found = ColorAt(
                    kind,
                    look,
                    color,
                    Scale(
                        pixel % Size,
                        sample % Samples
                    ),
                    Scale(
                        pixel / Size,
                        sample / Samples
                    )
                );
                if (found is Vector3 part)
                {
                    sum += part;
                    covered++;
                }
            }

            Vector3 average = covered == 0 ? color : sum / covered;
            picture[pixel * 4] = (byte)MathF.Round(average.X);
            picture[(pixel * 4) + 1] = (byte)MathF.Round(average.Y);
            picture[(pixel * 4) + 2] = (byte)MathF.Round(average.Z);
            picture[(pixel * 4) + 3] = (byte)(255 * covered / (Samples * Samples));
        }

        return picture;
    }

    /// <summary>
    /// Returns the place of a sample.
    /// </summary>
    /// <param name="pixel">The number of its pixel.</param>
    /// <param name="sample">Its number in the pixel.</param>
    private static float Scale(
        int pixel,
        int sample
    )
    {
        return (2f * (pixel + ((sample + 0.5f) / Samples)) / Size) - 1f;
    }

    /// <summary>
    /// Returns true on the ring of a sorter's plate.
    /// </summary>
    /// <param name="distance">The distance from the middle.</param>
    private static bool IsRing(float distance)
    {
        return distance is > 0.13f and < 0.23f;
    }

    /// <summary>
    /// Returns the color at a place, or null outside of the picture.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="look">The number of its look.</param>
    /// <param name="color">Its color.</param>
    /// <param name="x">The place to the right.</param>
    /// <param name="y">The place upwards.</param>
    private static Vector3? ColorAt(
        BeltKind kind,
        int look,
        Vector3 color,
        float x,
        float y
    )
    {
        float edge = new Vector2(
            Math.Max(
                0f,
                Math.Abs(x) - 0.95f + Corner
            ),
            Math.Max(
                0f,
                Math.Abs(y) - 0.95f + Corner
            )
        ).Length();
        if (edge > Corner)
        {
            return null;
        }

        if (Math.Max(
            Math.Abs(x),
            Math.Abs(y)
        ) > 0.76f)
        {
            return color;
        }

        return kind switch
        {
            BeltKind.Stacker => BasketAt(
                color,
                x,
                y
            ),
            BeltKind.Splitter => ClawAt(
                color,
                Math.Abs(x),
                y
            ),
            BeltKind.Teleporter => TeleporterAt(
                color,
                MathF.Sqrt((x * x) + (y * y))
            ),
            BeltKind.Sorter when IsRing(MathF.Sqrt((x * x) + (y * y))) => color,
            BeltKind.RoundRobin when IsWayIn(
                x,
                y
            ) => color,
            _ => IsSign(
                kind,
                look,
                x,
                y
            ) ? SignColor : BeltColor,
        };
    }

    /// <summary>
    /// Returns true on the sign of a piece.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="look">The number of its look.</param>
    /// <param name="x">The place to the right.</param>
    /// <param name="y">The place upwards.</param>
    private static bool IsSign(
        BeltKind kind,
        int look,
        float x,
        float y
    )
    {
        return kind switch
        {
            BeltKind.RotatingGrabber => IsTurn(
                PieceLooks.Exit(
                    kind,
                    look
                ) == Side.Left ? -x : x,
                y
            ),
            BeltKind.Sorter => IsCrossing(
                x,
                y
            ),
            BeltKind.RoundRobin => IsWayIn(
                y,
                -Math.Abs(x)
            ),
            _ => (Math.Abs(x) < 0.1f && y > -0.6f && y < 0.35f) || IsHead(
                x,
                y,
                0.3f,
                0.65f,
                0.35f
            ),
        };
    }

    /// <summary>
    /// Returns true in the head of an arrow.
    /// </summary>
    /// <param name="across">The place across the arrow, from its middle.</param>
    /// <param name="along">The place along the arrow.</param>
    /// <param name="from">The place of the end of the head.</param>
    /// <param name="to">The place of its tip.</param>
    /// <param name="half">Half its width.</param>
    private static bool IsHead(
        float across,
        float along,
        float from,
        float to,
        float half
    )
    {
        float share = (to - along) / (to - from);
        return share is >= 0f and <= 1f && Math.Abs(across) < half * share;
    }

    /// <summary>
    /// Returns true on three quarters of a circle with an arrow that ends at the top.
    /// </summary>
    /// <param name="x">The place to the side it turns to.</param>
    /// <param name="y">The place upwards.</param>
    private static bool IsTurn(
        float x,
        float y
    )
    {
        const float Radius = 0.4f;
        float degrees = MathF.Atan2(
            x,
            y
        ) * 180f / MathF.PI;
        bool isOnCircle = Math.Abs(MathF.Sqrt((x * x) + (y * y)) - Radius) < 0.095f;
        return (isOnCircle && (degrees > 90f || degrees < -12f)) || IsHead(
            y - Radius,
            x,
            -0.1f,
            0.27f,
            0.25f
        );
    }

    /// <summary>
    /// Returns true on a round plate with a way in and three arrows out.
    /// </summary>
    /// <param name="x">The place to the right.</param>
    /// <param name="y">The place upwards.</param>
    private static bool IsCrossing(
        float x,
        float y
    )
    {
        float right = Math.Abs(x);
        bool isPlate = MathF.Sqrt((x * x) + (y * y)) < 0.13f;
        bool isWayIn = right < 0.09f && y > -0.66f && y < -0.28f;
        return isPlate || isWayIn || IsHead(
            x,
            y,
            0.3f,
            0.62f,
            0.24f
        ) || IsHead(
            y,
            right,
            0.3f,
            0.62f,
            0.24f
        );
    }

    /// <summary>
    /// Returns true on an arrow of a round robin, which points from an edge to the middle.
    /// </summary>
    /// <param name="across">The place across the arrow, from its middle.</param>
    /// <param name="along">The place along the arrow, which is 0 in the middle of the picture.</param>
    private static bool IsWayIn(
        float across,
        float along
    )
    {
        return (Math.Abs(across) < 0.1f && along > -0.64f && along < -0.36f) || IsHead(
            across,
            along,
            -0.38f,
            -0.08f,
            0.25f
        );
    }

    /// <summary>
    /// Returns the color of a teleporter: a ring and a disc of light.
    /// </summary>
    /// <param name="color">Its color.</param>
    /// <param name="distance">The distance from the middle.</param>
    private static Vector3 TeleporterAt(
        Vector3 color,
        float distance
    )
    {
        return distance switch
        {
            < 0.2f => Vector3.Lerp(
                color,
                SignColor,
                0.6f
            ),
            > 0.36f and < 0.6f => color,
            _ => BeltColor,
        };
    }

    /// <summary>
    /// Returns the color of a claw that takes an item off a stack.
    /// </summary>
    /// <param name="color">The color of the claw.</param>
    /// <param name="side">The place to either side.</param>
    /// <param name="y">The place upwards.</param>
    private static Vector3 ClawAt(
        Vector3 color,
        float side,
        float y
    )
    {
        const float Knee = 0.36f;
        const float KneeHeight = 0.36f;
        const float Half = 0.065f;
        var place = new Vector2(
            side,
            y
        );
        bool isFinger = DistanceTo(
            place,
            new Vector2(
                0.04f,
                0.56f
            ),
            new Vector2(
                Knee,
                KneeHeight
            )
        ) < Half || DistanceTo(
            place,
            new Vector2(
                Knee,
                KneeHeight
            ),
            new Vector2(
                0.3f,
                0.1f
            )
        ) < Half;
        bool isRope = side < 0.06f && y > 0.56f;
        if (isFinger || isRope || Vector2.Distance(
            place,
            new Vector2(
                0f,
                0.52f
            )
        ) < 0.17f)
        {
            return color;
        }

        bool isItem = y is (> 0.05f and < 0.36f) or (> -0.37f and < -0.08f) or (> -0.7f and < -0.41f);
        return isItem && side < 0.24f ? SignColor : BeltColor;
    }

    /// <summary>
    /// Returns how far a place is from a line.
    /// </summary>
    /// <param name="place">The place.</param>
    /// <param name="from">One end of the line.</param>
    /// <param name="to">The other end.</param>
    private static float DistanceTo(
        Vector2 place,
        Vector2 from,
        Vector2 to
    )
    {
        Vector2 line = to - from;
        float share = Math.Clamp(
            Vector2.Dot(
                place - from,
                line
            ) / line.LengthSquared(),
            0f,
            1f
        );
        return Vector2.Distance(
            place,
            from + (line * share)
        );
    }

    /// <summary>
    /// Returns the color of a basket full of items.
    /// </summary>
    /// <param name="color">The color of its rim.</param>
    /// <param name="x">The place to the right.</param>
    /// <param name="y">The place upwards.</param>
    private static Vector3 BasketAt(
        Vector3 color,
        float x,
        float y
    )
    {
        const float Bottom = -0.55f;
        const float Rim = 0f;
        if (Math.Abs(x) < 0.58f && Math.Abs(y - Rim - 0.06f) < 0.07f)
        {
            return color;
        }

        float share = (y - Bottom) / (Rim - Bottom);
        float half = 0.36f + (0.16f * share);
        if (share is >= 0f and <= 1f && Math.Abs(x) < half)
        {
            bool isLight = ((int)(((x / half) + 1f) * 3.5f) + (int)(share * 4f)) % 2 == 0;
            return isLight ? StrawColor : DarkStrawColor;
        }

        foreach (Vector2 item in new Vector2[]
        {
            new(
                -0.22f,
                0.24f
            ),
            new(
                0.22f,
                0.24f
            ),
            new(
                0f,
                0.45f
            ),
        })
        {
            if (y > Rim && Vector2.Distance(
                item,
                new Vector2(
                    x,
                    y
                )
            ) < 0.19f)
            {
                return SignColor;
            }
        }

        return BeltColor;
    }
}
