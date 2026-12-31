using System;
using System.Collections.Generic;
using System.Linq;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The basket of a stacker, and how it tips its stack out over the front. It only depends on how far the stack has
/// come, so it always fits the speed of the belts.
/// </summary>
public static class BasketFlip
{
    /// <summary>
    /// Height of the floor of the basket, which items stand on.
    /// </summary>
    public const float Floor = 0.205f;

    /// <summary>
    /// How far the hinge is in front of the middle of the piece, in cells.
    /// </summary>
    public const float HingeAt = 0.385f;

    /// <summary>
    /// Height of the hinge, at the rim.
    /// </summary>
    public const float HingeHeight = 0.46f;

    /// <summary>
    /// How far the basket tips, in degrees.
    /// </summary>
    public const float MaxDegrees = 112f;

    /// <summary>
    /// How far the stack has come when it falls out: all the way it stays in the basket until then, in cells.
    /// </summary>
    public const float LetsGoAt = 0.25f;

    /// <summary>
    /// How far the stack has come when the basket starts to swing back, in cells.
    /// </summary>
    private const float SwingsBackAt = 0.33f;

    /// <summary>
    /// How far the stack has come when the basket is back. The first item of the next one comes over the rim after
    /// that.
    /// </summary>
    private const float IsBackAt = 0.6f;

    /// <summary>
    /// The height of the underside of the basket.
    /// </summary>
    private const float Bottom = 0.185f;

    /// <summary>
    /// How high the wall is where a belt leads in, as a share of its height elsewhere.
    /// </summary>
    private const float LowWall = 0.68f;

    /// <summary>
    /// The angle from the middle of the low part of the wall to where it starts to rise, in degrees.
    /// </summary>
    private const float RisesAt = 28f;

    /// <summary>
    /// The angle from there to where the wall has its full height, in degrees.
    /// </summary>
    private const float IsHighAt = 50f;

    /// <summary>
    /// Returns the height of a part of the basket's wall.
    /// </summary>
    /// <param name="share">The height as a share: 0 at the bottom, 1 at the rim.</param>
    public static float HeightAt(float share)
    {
        return Bottom + ((HingeHeight - Bottom) * share);
    }

    /// <summary>
    /// Returns how high the wall is on a side, as a share: 0 at the bottom, 1 at the hinge.
    /// </summary>
    /// <param name="degrees">The side, as an angle from the front to the right.</param>
    /// <param name="openings">The sides that belts lead in from, by quarter turns from the front to the right.</param>
    public static float WallAt(
        float degrees,
        IEnumerable<int> openings
    )
    {
        float nearest = openings.Min(turns => Math.Abs(MathF.IEEERemainder(
            degrees - (90f * turns),
            360f
        )));
        return LowWall + ((1f - LowWall) * Easing.Between(
            nearest,
            RisesAt,
            IsHighAt
        ));
    }

    /// <summary>
    /// Returns how far the basket is tipped forward, in degrees.
    /// </summary>
    /// <param name="travel">How far the stack that leaves has come, in cells.</param>
    public static float Degrees(float travel)
    {
        return MaxDegrees * (travel < SwingsBackAt
            ? Easing.Of(travel / LetsGoAt)
            : 1f - Easing.Between(
                travel,
                SwingsBackAt,
                IsBackAt
            ));
    }

    /// <summary>
    /// Returns where the stack in the basket is while the basket tips: how far in front of the middle of the piece, how
    /// high, and how far it is tipped forward, in degrees.
    /// </summary>
    /// <param name="travel">How far the stack has come, in cells.</param>
    public static (float Along, float Height, float Degrees) StackAt(float travel)
    {
        float degrees = Degrees(Math.Min(
            travel,
            LetsGoAt
        ));
        (float sin, float cos) = MathF.SinCos(degrees * MathF.PI / 180f);
        const float Up = Floor - HingeHeight;
        return (HingeAt - (HingeAt * cos) + (Up * sin), HingeHeight + (HingeAt * sin) + (Up * cos), degrees);
    }

    /// <summary>
    /// Returns the outer radius of the basket, in cells.
    /// </summary>
    /// <param name="share">The height as a share: 0 at the bottom, 1 at the rim.</param>
    public static float RadiusAt(float share)
    {
        return 0.27f + (0.1f * MathF.Sin(share * MathF.PI / 2f));
    }
}
