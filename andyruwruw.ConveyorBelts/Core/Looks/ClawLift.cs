using System;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The way of items that the claw of a splitter takes off the top of a stack and sets down on the next piece. It only
/// depends on how far the items have come, so it always fits the speed of the belts.
/// </summary>
public static class ClawLift
{
    /// <summary>
    /// How much higher items are carried than they were on the stack. That is enough to get over the stopper.
    /// </summary>
    public const float Lift = 0.22f;

    /// <summary>
    /// How far items have come when the claw has closed around them, as a share of the way until it lets go.
    /// </summary>
    private const float HoldsAt = 0.12f;

    /// <summary>
    /// The same for when they have been lifted.
    /// </summary>
    private const float IsUpAt = 0.38f;

    /// <summary>
    /// The same for when they start to move forward.
    /// </summary>
    private const float LeavesAt = 0.28f;

    /// <summary>
    /// The same for when they are above the place where they get set down.
    /// </summary>
    private const float IsOverAt = 0.77f;

    /// <summary>
    /// The same for when they start to go down.
    /// </summary>
    private const float GoesDownAt = 0.7f;

    /// <summary>
    /// How far items have come when the claw lets go of them on the next piece, in cells.
    /// </summary>
    private const float LetsGoAtPiece = 0.65f;

    /// <summary>
    /// The same in front of a gate, which the items go through without the claw.
    /// </summary>
    private const float LetsGoAtGate = 0.4f;

    /// <summary>
    /// How far in front of the middle of the splitter they are set down then: between the stack and the gate.
    /// </summary>
    private const float GatePlace = 0.3f;

    /// <summary>
    /// How much of the way they need after that to be where the belt would have them, in cells.
    /// </summary>
    private const float CatchUp = 0.2f;

    /// <summary>
    /// Returns how far items have come when the claw lets go of them, in cells.
    /// </summary>
    /// <param name="isGateNext">True when a gate is in front of the splitter.</param>
    public static float LetsGoAt(bool isGateNext)
    {
        return isGateNext ? LetsGoAtGate : LetsGoAtPiece;
    }

    /// <summary>
    /// Returns how far the claw has closed around the items it takes next, from 0 to 1.
    /// </summary>
    /// <param name="travel">How far they have come, in cells.</param>
    /// <param name="isGateNext">True when a gate is in front of the splitter.</param>
    public static float Hold(
        float travel,
        bool isGateNext
    )
    {
        return Easing.Between(
            travel / LetsGoAt(isGateNext),
            0f,
            HoldsAt
        );
    }

    /// <summary>
    /// Returns where items are: how far in front of the middle of the splitter, and how high.
    /// </summary>
    /// <param name="travel">How far they have come, in cells.</param>
    /// <param name="from">Their height on the stack.</param>
    /// <param name="to">The height they would have now without the claw.</param>
    /// <param name="isGateNext">True when a gate is in front of the splitter.</param>
    public static (float Along, float Height) At(
        float travel,
        float from,
        float to,
        bool isGateNext
    )
    {
        float letsGo = LetsGoAt(isGateNext);
        float place = isGateNext ? GatePlace : letsGo;
        float share = travel / letsGo;
        if (share >= 1f)
        {
            float behind = (letsGo - place) * Math.Max(
                0f,
                1f - ((travel - letsGo) / CatchUp)
            );
            return (travel - behind, to);
        }

        float carried = from + (Lift * Easing.Between(
            share,
            HoldsAt,
            IsUpAt
        ));
        return (
            place * Easing.Between(
                share,
                LeavesAt,
                IsOverAt
            ),
            carried + ((to - carried) * Easing.Between(
                share,
                GoesDownAt,
                1f
            ))
        );
    }
}
