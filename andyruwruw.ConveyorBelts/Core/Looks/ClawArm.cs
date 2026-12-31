using System;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The little crane of one splitter and how its claw moves. The claw holds on to the items it carries, and hangs over
/// the stack the rest of the time. The arm is as high as the stack needs it to be.
/// </summary>
public sealed class ClawArm
{
    /// <summary>
    /// How far the mast is to the right of the middle of the piece, and in front of it.
    /// </summary>
    public const float MastAt = 0.42f;

    /// <summary>
    /// How far the joints of the fingers are from the middle of the claw.
    /// </summary>
    public const float JointAt = 0.045f;

    /// <summary>
    /// The length of a finger.
    /// </summary>
    public const float Finger = 0.2f;

    /// <summary>
    /// Height of the arm when it doesn't have to be higher.
    /// </summary>
    public const float LowestArm = 0.8f;

    /// <summary>
    /// How far the claw is below the arm at least.
    /// </summary>
    public const float ShortestRope = 0.13f;

    /// <summary>
    /// How far the joints are above the items it holds, unless the tips would touch what is below.
    /// </summary>
    private const float AboveItem = 0.06f;

    /// <summary>
    /// How far the tips are above the lower side of the lowest item at least.
    /// </summary>
    private const float AboveFloor = 0.01f;

    /// <summary>
    /// How far the tips are above the stack while the claw waits.
    /// </summary>
    private const float AboveStack = 0.05f;

    /// <summary>
    /// How much wider than an item the claw opens.
    /// </summary>
    private const float Slack = 0.05f;

    /// <summary>
    /// The farthest the claw can open.
    /// </summary>
    private const float WidestOpening = 0.225f;

    /// <summary>
    /// How fast the claw opens.
    /// </summary>
    private const float OpenRate = 25f;

    /// <summary>
    /// How fast the claw goes back.
    /// </summary>
    private const float ReturnRate = 11f;

    /// <summary>
    /// How fast the arm changes its height.
    /// </summary>
    private const float ArmRate = 5f;

    /// <summary>
    /// The claw only goes back to the middle once it is less than this below its place there, so it doesn't run into
    /// the stack.
    /// </summary>
    private const float ReturnsBelow = 0.2f;

    /// <summary>
    /// The claw while there is nothing to do.
    /// </summary>
    private static readonly ClawPose Resting = new(
        0f,
        0.62f,
        0.13f
    );

    /// <summary>
    /// The claw when it started to close around the items it holds.
    /// </summary>
    private ClawPose _start;

    /// <summary>
    /// True while it holds items.
    /// </summary>
    private bool _isHolding;

    /// <summary>
    /// True until it moves for the first time, which puts it above the stack at once.
    /// </summary>
    private bool _isResting;

    /// <summary>
    /// Creates it at rest.
    /// </summary>
    public ClawArm()
    {
        Rest();
    }

    /// <summary>
    /// Returns how far the claw has closed around an item that leaves a splitter: 0 while it has nothing to do with it,
    /// and 1 while it carries it.
    /// </summary>
    /// <param name="item">The item, or null.</param>
    /// <param name="next">The kind of piece it goes to, or null for a building.</param>
    public static float HoldOn(
        BeltItem item,
        BeltKind? next
    )
    {
        bool isGateNext = ItemPath.IsGateBefore(next);
        return item == null || item.Travel >= ClawLift.LetsGoAt(isGateNext) ? 0f : ClawLift.Hold(
            item.Travel,
            isGateNext
        );
    }

    /// <summary>
    /// Returns a number between two others.
    /// </summary>
    /// <param name="from">The first number.</param>
    /// <param name="to">The other number.</param>
    /// <param name="share">0 for the first one, 1 for the other.</param>
    private static float Mix(
        float from,
        float to,
        float share
    )
    {
        return from + ((to - from) * share);
    }

    /// <summary>
    /// Returns the claw around items.
    /// </summary>
    /// <param name="items">The items.</param>
    private static ClawPose Around(ClawLoad items)
    {
        float opening = Math.Clamp(
            items.Radius,
            JointAt,
            WidestOpening
        );
        float reach = MathF.Sqrt((Finger * Finger) - ((opening - JointAt) * (opening - JointAt)));
        return new ClawPose(
            items.Along,
            items.Top + Math.Max(
                AboveItem,
                reach - items.Thickness + AboveFloor
            ),
            opening
        );
    }

    /// <summary>
    /// Returns the open claw above a stack.
    /// </summary>
    /// <param name="stack">The stack, or null for none.</param>
    private static ClawPose Above(ClawLoad? stack)
    {
        return stack is ClawLoad items ? new ClawPose(
            Resting.Along,
            Math.Max(
                Resting.Height,
                items.Top + Finger + AboveStack
            ),
            Math.Clamp(
                items.Radius + Slack,
                Resting.Opening,
                WidestOpening
            )
        ) : Resting;
    }

    /// <summary>
    /// The claw as it is now.
    /// </summary>
    public ClawPose Claw { get; private set; }

    /// <summary>
    /// Height of the underside of the arm.
    /// </summary>
    public float ArmHeight { get; private set; }

    /// <summary>
    /// How far the arm is turned from the front to the right, in degrees.
    /// </summary>
    public float ArmDegrees => MathF.Atan2(
        -MastAt,
        Claw.Along - MastAt
    ) * 180f / MathF.PI;

    /// <summary>
    /// How far the claw is from the mast, seen from above.
    /// </summary>
    public float ArmReach => MathF.Sqrt((MastAt * MastAt) + ((Claw.Along - MastAt) * (Claw.Along - MastAt)));

    /// <summary>
    /// How far the fingers are spread, in degrees from hanging straight down.
    /// </summary>
    public float FingerDegrees => MathF.Asin((Claw.Opening - JointAt) / Finger) * 180f / MathF.PI;

    /// <summary>
    /// Puts it to rest at once.
    /// </summary>
    public void Rest()
    {
        _isHolding = false;
        _isResting = true;
        Claw = Resting;
        ArmHeight = LowestArm;
    }

    /// <summary>
    /// Moves it.
    /// </summary>
    /// <param name="items">The items it holds or takes next, or null for none.</param>
    /// <param name="hold">How far it has closed around them, see <see cref="HoldOn"/>.</param>
    /// <param name="stack">The stack on the splitter, or null for none.</param>
    /// <param name="seconds">Seconds since the last time.</param>
    public void Move(
        ClawLoad? items,
        float hold,
        ClawLoad? stack,
        float seconds
    )
    {
        seconds = _isResting ? float.PositiveInfinity : seconds;
        _isResting = false;
        if (items is ClawLoad held && hold > 0f)
        {
            if (!_isHolding)
            {
                _isHolding = true;
                _start = Claw;
            }

            ClawPose around = Around(held);
            Claw = new ClawPose(
                Mix(
                    _start.Along,
                    around.Along,
                    hold
                ),
                Mix(
                    _start.Height,
                    around.Height,
                    hold
                ),
                Mix(
                    _start.Opening,
                    around.Opening,
                    hold
                )
            );
        }
        else
        {
            _isHolding = false;
            GoBack(
                Above(stack),
                seconds
            );
        }

        float top = stack?.Top ?? 0f;
        ArmHeight = Math.Max(
            Claw.Height + ShortestRope,
            Mix(
                ArmHeight,
                Math.Max(
                    LowestArm,
                    top + ClawLift.Lift + AboveItem + ShortestRope
                ),
                Easing.Towards(
                    ArmRate,
                    seconds
                )
            )
        );
    }

    /// <summary>
    /// Moves the empty claw to its place above the stack: first open, then up, then back.
    /// </summary>
    /// <param name="place">That place.</param>
    /// <param name="seconds">Seconds since the last time.</param>
    private void GoBack(
        ClawPose place,
        float seconds
    )
    {
        float share = Easing.Towards(
            ReturnRate,
            seconds
        );
        float isHigh = Math.Clamp(
            1f - ((place.Height - Claw.Height) / ReturnsBelow),
            0f,
            1f
        );
        Claw = new ClawPose(
            Mix(
                Claw.Along,
                place.Along,
                share * isHigh
            ),
            Mix(
                Claw.Height,
                place.Height,
                share
            ),
            Mix(
                Claw.Opening,
                place.Opening,
                Easing.Towards(
                    OpenRate,
                    seconds
                )
            )
        );
    }
}
