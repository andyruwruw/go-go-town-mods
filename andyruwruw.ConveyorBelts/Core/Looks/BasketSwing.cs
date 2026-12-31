using System;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// How far the basket of one stacker is tipped now. It follows the stack that falls out of it.
/// </summary>
public sealed class BasketSwing
{
    /// <summary>
    /// How fast it falls back at most, in degrees per second.
    /// </summary>
    private const float FallSpeed = 900f;

    /// <summary>
    /// How far it is tipped forward, in degrees.
    /// </summary>
    public float Degrees { get; private set; }

    /// <summary>
    /// Sets the basket down at once.
    /// </summary>
    public void Rest()
    {
        Degrees = 0f;
    }

    /// <summary>
    /// Follows the stack that leaves a stacker. A stack that waits for a building already lies in front of the basket.
    /// </summary>
    /// <param name="network">All pieces.</param>
    /// <param name="belt">The stacker.</param>
    /// <param name="seconds">Seconds since the last time.</param>
    public void Move(
        BeltNetwork network,
        Belt belt,
        float seconds
    )
    {
        BeltItem stack = network.LeavingFrom(belt);
        float wanted = stack == null || stack.IsAtWall ? 0f : BasketFlip.Degrees(stack.Travel);
        if (stack == null || stack.Travel > BasketFlip.LetsGoAt)
        {
            wanted = Math.Min(
                wanted,
                Degrees
            );
        }

        Degrees = Math.Max(
            wanted,
            Degrees - (FallSpeed * seconds)
        );
    }
}
