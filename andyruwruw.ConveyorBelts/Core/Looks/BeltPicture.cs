using System;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// Draws the moving belt: rubber segments with rounded corners, and one arrow per cell.
/// </summary>
public static class BeltPicture
{
    /// <summary>
    /// Width of the picture, across the belt, in pixels.
    /// </summary>
    public const int Width = 256;

    /// <summary>
    /// Height of the picture, along one cell of belt, in pixels.
    /// </summary>
    public const int Height = 512;

    /// <summary>
    /// How many segments there are per cell.
    /// </summary>
    private const int Segments = 4;

    /// <summary>
    /// The size of a pixel, in cells.
    /// </summary>
    private const float Pixel = 1f / Height;

    /// <summary>
    /// Half the width of a segment, in cells.
    /// </summary>
    private const float HalfSegment = 0.232f;

    /// <summary>
    /// Half the gap between two segments, in cells.
    /// </summary>
    private const float HalfGap = 0.009f;

    /// <summary>
    /// How far the lines at the edges are from the middle of the belt, in cells.
    /// </summary>
    private const float LineAt = 0.257f;

    /// <summary>
    /// The color between the segments.
    /// </summary>
    private static readonly float[] Gap = { 33f, 36f, 43f };

    /// <summary>
    /// The color of the segments.
    /// </summary>
    private static readonly float[] Rubber = { 66f, 71f, 82f };

    /// <summary>
    /// The color of the lines on the segments and at the edges.
    /// </summary>
    private static readonly float[] Line = { 98f, 105f, 119f };

    /// <summary>
    /// The color of the arrows.
    /// </summary>
    private static readonly float[] Paint = { 226f, 231f, 238f };

    /// <summary>
    /// Returns the pixels, 4 bytes each, from the bottom left. The arrow points up, and the top continues at the
    /// bottom.
    /// </summary>
    public static byte[] Draw()
    {
        var pixels = new byte[Width * Height * 4];
        for (int row = 0; row < Height; row++)
        {
            for (int column = 0; column < Width; column++)
            {
                float across = (((column + 0.5f) / Width) - 0.5f) * 2f * BeltSizes.HalfBelt;
                DrawPixel(
                    pixels,
                    ((row * Width) + column) * 4,
                    Math.Abs(across),
                    (row + 0.5f) / Height
                );
            }
        }

        return pixels;
    }

    /// <summary>
    /// Returns a value between two others.
    /// </summary>
    /// <param name="from">The value at 0.</param>
    /// <param name="to">The value at 1.</param>
    /// <param name="amount">How far to go, from 0 to 1.</param>
    private static float Mix(
        float from,
        float to,
        float amount
    )
    {
        return from + ((to - from) * amount);
    }

    /// <summary>
    /// Draws one pixel.
    /// </summary>
    /// <param name="pixels">All pixels.</param>
    /// <param name="offset">Where this one starts.</param>
    /// <param name="across">How far it is from the middle of the belt, in cells.</param>
    /// <param name="along">How far it is along the belt, in cells.</param>
    private static void DrawPixel(
        byte[] pixels,
        int offset,
        float across,
        float along
    )
    {
        const float Length = 1f / Segments;

        // Half a segment on, so the arrow in the middle of the picture lies on one segment.
        float inSegment = ((along + (Length / 2f)) % Length) - (Length / 2f);
        float half = (Length / 2f) - HalfGap;
        float segment = Box(
            across,
            inSegment,
            HalfSegment,
            half,
            0.035f
        );
        float isSegment = Cover(segment);

        // Lit from the front: the front edge of a segment catches the light, and the back edge is in the shade.
        float light = 1f + (0.16f * inSegment / half);
        float isRim = Cover(Math.Abs(segment + 0.007f) - 0.0025f) * Math.Clamp(
            inSegment * 14f,
            0f,
            1f
        );
        float isRidge = 0.5f * Cover(Box(
            across,
            Math.Abs(inSegment) - 0.034f,
            0.185f,
            0.0035f,
            0.0035f
        ));
        float isEdgeLine = Cover(Box(
            across - LineAt,
            (along % (Length / 2f)) - (Length / 4f),
            0.0045f,
            0.04f,
            0.0045f
        ));
        float isArrow = Cover(Arrow(
            across,
            along - 0.5f
        )) * (0.25f + (0.75f * isSegment));
        for (int channel = 0; channel < 3; channel++)
        {
            float color = Mix(
                Gap[channel],
                Rubber[channel] * light,
                isSegment
            );
            color = Mix(
                color,
                Line[channel],
                Math.Max(
                    isEdgeLine,
                    isSegment * Math.Max(
                        isRim,
                        isRidge
                    )
                )
            );
            color = Mix(
                color,
                Paint[channel],
                isArrow
            );
            pixels[offset + channel] = (byte)Math.Clamp(
                color,
                0f,
                255f
            );
        }

        pixels[offset + 3] = 255;
    }

    /// <summary>
    /// Returns the distance to the arrow, below 0 inside it. It is a bent line with round ends.
    /// </summary>
    /// <param name="across">How far the point is from the middle of the belt, in cells.</param>
    /// <param name="along">How far the point is in front of the middle of the arrow, in cells.</param>
    private static float Arrow(
        float across,
        float along
    )
    {
        const float HalfWidth = 0.13f;
        const float Rise = 0.115f;
        const float Tip = Rise / 2f;
        float onLine = Math.Clamp(
            ((across * HalfWidth) + ((Tip - along) * Rise)) / ((HalfWidth * HalfWidth) + (Rise * Rise)),
            0f,
            1f
        );
        return Length(
            across - (onLine * HalfWidth),
            along - Tip + (onLine * Rise)
        ) - 0.036f;
    }

    /// <summary>
    /// Returns the distance to a box with rounded corners, below 0 inside it.
    /// </summary>
    /// <param name="x">How far the point is from the middle of the box.</param>
    /// <param name="y">How far the point is above the middle of the box.</param>
    /// <param name="halfWidth">Half the width of the box.</param>
    /// <param name="halfHeight">Half the height of the box.</param>
    /// <param name="radius">The radius of the corners.</param>
    private static float Box(
        float x,
        float y,
        float halfWidth,
        float halfHeight,
        float radius
    )
    {
        float right = Math.Abs(x) - halfWidth + radius;
        float up = Math.Abs(y) - halfHeight + radius;
        return Length(
            Math.Max(
                right,
                0f
            ),
            Math.Max(
                up,
                0f
            )
        ) + Math.Min(
            Math.Max(
                right,
                up
            ),
            0f
        ) - radius;
    }

    /// <summary>
    /// Returns how much of a pixel is covered by something, from 0 to 1.
    /// </summary>
    /// <param name="distance">The distance to its edge in cells, below 0 inside it.</param>
    private static float Cover(float distance)
    {
        return Math.Clamp(
            0.5f - (distance / Pixel),
            0f,
            1f
        );
    }

    /// <summary>
    /// Returns the length of a line.
    /// </summary>
    /// <param name="x">How far it goes to the right.</param>
    /// <param name="y">How far it goes up.</param>
    private static float Length(
        float x,
        float y
    )
    {
        return MathF.Sqrt((x * x) + (y * y));
    }
}
