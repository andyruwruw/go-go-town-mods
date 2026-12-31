using System;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// How far a belt moves somebody who stands or walks on it.
/// </summary>
public static class BeltPush
{
    /// <summary>
    /// The fastest a belt pushes, as a share of how fast somebody walks. They can always walk against it.
    /// </summary>
    private const float StrongestShare = 0.6f;

    /// <summary>
    /// Returns true when a piece moves people: belts do, and sorters, which send everybody to their front. Other plates
    /// and round pieces don't.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    public static bool Moves(BeltKind kind)
    {
        return kind == BeltKind.Sorter || PieceLooks.Middle(kind) == PieceMiddle.Belt;
    }

    /// <summary>
    /// Returns how far to move somebody, in cells along X and Y. Those who stand still also move to the middle of the
    /// belt, so they stay on it around corners.
    /// </summary>
    /// <param name="towards">Where the belt runs to.</param>
    /// <param name="offset">Where they are, from the middle of the piece.</param>
    /// <param name="beltSpeed">Cells per second of the belt.</param>
    /// <param name="walkSpeed">Cells per second they walk.</param>
    /// <param name="isWalking">Whether they walk now.</param>
    /// <param name="seconds">The time that passed.</param>
    public static (float X, float Y) Shift(
        Direction towards,
        (float X, float Y) offset,
        float beltSpeed,
        float walkSpeed,
        bool isWalking,
        float seconds
    )
    {
        float way = Math.Min(
            beltSpeed,
            walkSpeed * StrongestShare
        ) * seconds;
        bool isAlongX = towards.StepX() != 0;
        float across = isWalking ? 0f : -Math.Clamp(
            isAlongX ? offset.Y : offset.X,
            -way,
            way
        );
        return isAlongX ? (towards.StepX() * way, across) : (across, towards.StepY() * way);
    }
}
