using System;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// Draws the picture of the pieces' group in the build menu: a belt with an arrow above it, in the style of the game's
/// picture for storage, with a thick black outline, a light fill, and a soft shadow.
/// </summary>
public static class MenuPicture
{
    /// <summary>
    /// Width and height of the picture, in pixels.
    /// </summary>
    public const int Size = 256;

    /// <summary>
    /// Width of the black outline, in pixels.
    /// </summary>
    private const float Outline = 16f;

    /// <summary>
    /// How far the darker edge goes into the fill, in pixels.
    /// </summary>
    private const float Edge = 9f;

    /// <summary>
    /// How far the shadow is below the shapes, in pixels.
    /// </summary>
    private const float ShadowDrop = 8f;

    /// <summary>
    /// How dark the shadow is, from 0 to 1.
    /// </summary>
    private const float ShadowStrength = 0.35f;

    /// <summary>
    /// The colour of the shapes, as red, green, and blue.
    /// </summary>
    private static readonly float[] Fill = { 249f, 219f, 187f };

    /// <summary>
    /// The colour of the shapes at their lower edges.
    /// </summary>
    private static readonly float[] LowerEdge = { 231f, 146f, 90f };

    /// <summary>
    /// The colour inside the wheels of the belt.
    /// </summary>
    private static readonly float[] Inside = { 255f, 251f, 247f };

    /// <summary>
    /// The middles of the wheels, in pixels from the left.
    /// </summary>
    private static readonly float[] Wheels = { 66f, 128f, 190f };

    /// <summary>
    /// Returns the picture as red, green, blue, and alpha of each pixel, row by row from the bottom left.
    /// </summary>
    public static byte[] Paint()
    {
        var pixels = new byte[Size * Size * 4];
        for (int i = 0; i < Size * Size; i++)
        {
            PaintPixel(
                pixels,
                i * 4,
                (i % Size) + 0.5f,
                (i / Size) + 0.5f
            );
        }

        return pixels;
    }

    /// <summary>
    /// Sets one pixel.
    /// </summary>
    /// <param name="pixels">The picture.</param>
    /// <param name="offset">Where the pixel starts in the picture.</param>
    /// <param name="x">The pixel's middle from the left.</param>
    /// <param name="y">The pixel's middle from the bottom.</param>
    private static void PaintPixel(
        byte[] pixels,
        int offset,
        float x,
        float y
    )
    {
        float distance = Distance(
            x,
            y
        );
        float fill = Cover(distance);
        float isWheel = Cover(Belt(
            x,
            y
        )) * (1f - fill) * Cover(Outline - distance);
        float solid = Cover(distance - Outline);
        float shadow = ShadowStrength * Math.Clamp(
            1f - ((Distance(
                x,
                y + ShadowDrop
            ) - Outline) / ShadowDrop),
            0f,
            1f
        );
        float alpha = Math.Max(
            solid,
            shadow
        );
        if (isWheel > 0f)
        {
            alpha = 1f;
        }

        // Edges that face down are darker, as if light came from above.
        float slope = Distance(
            x,
            y + 1f
        ) - Distance(
            x,
            y - 1f
        );
        float shade = Math.Clamp(
            1f + (distance / Edge),
            0f,
            1f
        ) * Math.Clamp(
            0.35f - (slope * 0.4f),
            0f,
            1f
        );
        for (int channel = 0; channel < 3; channel++)
        {
            float color = Fill[channel] + ((LowerEdge[channel] - Fill[channel]) * shade);
            pixels[offset + channel] = (byte)((color * fill) + (Inside[channel] * isWheel));
        }

        pixels[offset + 3] = (byte)(255f * alpha);
    }

    /// <summary>
    /// Returns how much of a pixel is inside a shape, from 0 to 1.
    /// </summary>
    /// <param name="distance">The pixel's distance from the edge of the shape, negative inside.</param>
    private static float Cover(float distance)
    {
        return Math.Clamp(
            0.5f - distance,
            0f,
            1f
        );
    }

    /// <summary>
    /// Returns the distance of a point from the edge of the light shapes, negative inside.
    /// </summary>
    /// <param name="x">The point from the left.</param>
    /// <param name="y">The point from the bottom.</param>
    private static float Distance(
        float x,
        float y
    )
    {
        float belt = Belt(
            x,
            y
        );
        foreach (float wheel in Wheels)
        {
            belt = Math.Max(
                belt,
                22f - Length(
                    x - wheel,
                    y - 63f
                )
            );
        }

        return Math.Min(
            belt,
            Arrow(
                x,
                y
            )
        );
    }

    /// <summary>
    /// Returns the distance of a point from the belt without its wheels.
    /// </summary>
    /// <param name="x">The point from the left.</param>
    /// <param name="y">The point from the bottom.</param>
    private static float Belt(
        float x,
        float y
    )
    {
        return Box(
            x - 128f,
            y - 63f,
            102f,
            40f,
            40f
        );
    }

    /// <summary>
    /// Returns the distance of a point from the arrow above the belt.
    /// </summary>
    /// <param name="x">The point from the left.</param>
    /// <param name="y">The point from the bottom.</param>
    private static float Arrow(
        float x,
        float y
    )
    {
        float fromMiddle = Math.Abs(y - 181f);
        float shaft = Box(
            x - 98f,
            fromMiddle,
            62f,
            19f,
            7f
        );
        float head = Head(
            x,
            fromMiddle
        ) - 8f;
        return Math.Min(
            shaft,
            head
        );
    }

    /// <summary>
    /// Returns the distance of a point from the triangle at the tip of the arrow.
    /// </summary>
    /// <param name="x">The point from the left.</param>
    /// <param name="fromMiddle">How far the point is above or below the middle of the arrow.</param>
    private static float Head(
        float x,
        float fromMiddle
    )
    {
        const float Start = 152f;
        const float Tip = 202f;
        const float Half = 34f;
        float along = Math.Clamp(
            (((x - Start) * (Tip - Start)) - ((fromMiddle - Half) * Half))
                / (((Tip - Start) * (Tip - Start)) + (Half * Half)),
            0f,
            1f
        );
        float toSide = Length(
            x - Start - (along * (Tip - Start)),
            fromMiddle - Half + (along * Half)
        );
        float toBack = Length(
            x - Start,
            Math.Max(
                fromMiddle - Half,
                0f
            )
        );
        bool isInside = x > Start && fromMiddle < Half * (Tip - x) / (Tip - Start);
        return Math.Min(
            toSide,
            toBack
        ) * (isInside ? -1f : 1f);
    }

    /// <summary>
    /// Returns the distance of a point from a box with round corners around the origin.
    /// </summary>
    /// <param name="x">The point from left to right.</param>
    /// <param name="y">The point from bottom to top.</param>
    /// <param name="halfWidth">Half of the box's width.</param>
    /// <param name="halfHeight">Half of the box's height.</param>
    /// <param name="radius">The radius of its corners.</param>
    private static float Box(
        float x,
        float y,
        float halfWidth,
        float halfHeight,
        float radius
    )
    {
        float across = Math.Abs(x) - halfWidth + radius;
        float along = Math.Abs(y) - halfHeight + radius;
        return Length(
            Math.Max(
                across,
                0f
            ),
            Math.Max(
                along,
                0f
            )
        ) + Math.Min(
            Math.Max(
                across,
                along
            ),
            0f
        ) - radius;
    }

    /// <summary>
    /// Returns the length of a vector.
    /// </summary>
    /// <param name="x">Its first part.</param>
    /// <param name="y">Its second part.</param>
    private static float Length(
        float x,
        float y
    )
    {
        return MathF.Sqrt((x * x) + (y * y));
    }
}
