using System;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// Movements that start and end slowly.
/// </summary>
public static class Easing
{
    /// <summary>
    /// Returns a share between 0 and 1 that starts and ends slowly.
    /// </summary>
    /// <param name="share">A share that grows evenly. Below 0 and above 1 it counts as those.</param>
    public static float Of(float share)
    {
        share = Math.Clamp(
            share,
            0f,
            1f
        );
        return share * share * (3f - (2f * share));
    }

    /// <summary>
    /// Returns how much of a movement is done, from 0 to 1.
    /// </summary>
    /// <param name="now">The time or place now.</param>
    /// <param name="start">Where the movement starts.</param>
    /// <param name="end">Where it ends.</param>
    public static float Between(
        float now,
        float start,
        float end
    )
    {
        return Of((now - start) / (end - start));
    }

    /// <summary>
    /// Returns how much of the way to a goal is done in some time, from 0 to 1. The rest of the way gets shorter by the
    /// same share every second, so the goal may move too.
    /// </summary>
    /// <param name="rate">How fast it is.</param>
    /// <param name="seconds">The time.</param>
    public static float Towards(
        float rate,
        float seconds
    )
    {
        return 1f - MathF.Exp(-rate * seconds);
    }
}
