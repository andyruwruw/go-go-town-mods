using System;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The way of an item from the middle of one piece or building to the middle of the next: over the edge of round bases,
/// into baskets, out of them, and in the claw of a splitter.
/// </summary>
public static class ItemPath
{
    /// <summary>
    /// Height of the plate or pad on a round base, which items stand on.
    /// </summary>
    public const float HubItems = 0.195f;

    /// <summary>
    /// Height of the turntable of a rotating grabber.
    /// </summary>
    public const float TurntableTop = 0.185f;

    /// <summary>
    /// How far an item has come when it is on the edge of the next piece, in cells.
    /// </summary>
    private const float EdgeAt = 0.6f;

    /// <summary>
    /// How much of the way an item needs to get up or down an edge, in cells.
    /// </summary>
    private const float EdgeWidth = 0.2f;

    /// <summary>
    /// How far an item has come when it hops off to get into a basket, in cells.
    /// </summary>
    private const float HopsAt = 0.3f;

    /// <summary>
    /// How high it hops for that.
    /// </summary>
    private const float HopHeight = 0.36f;

    /// <summary>
    /// How far a stack from a basket has come when it stands on the belt again, in cells.
    /// </summary>
    private const float LandsAt = 0.65f;

    /// <summary>
    /// The same in front of a gate, which the stack has to fit through.
    /// </summary>
    private const float LandsBeforeGateAt = 0.45f;

    /// <summary>
    /// Returns true when items go through a gate to get to a piece from behind.
    /// </summary>
    /// <param name="kind">The kind of piece, or null for a building.</param>
    public static bool IsGateBefore(BeltKind? kind)
    {
        return kind is null or BeltKind.Grabber or BeltKind.SmartGrabber;
    }

    /// <summary>
    /// Returns where an item is: how far along its way, how high above it, and how far it is tipped forward, in
    /// degrees.
    /// </summary>
    /// <param name="from">The kind of piece it comes from, or null for a building.</param>
    /// <param name="to">The kind of piece it goes to, or null for a building.</param>
    /// <param name="travel">How far it has come, from 0 to 1.</param>
    /// <param name="pile">How high the stack is that it lands on.</param>
    /// <param name="below">How high the stack is that a claw takes it from.</param>
    public static (float Along, float Height, float Degrees) At(
        BeltKind? from,
        BeltKind? to,
        float travel,
        float pile = 0f,
        float below = 0f
    )
    {
        float height = HeightAt(
            from,
            to,
            travel,
            pile
        );
        bool isGateNext = IsGateBefore(to);
        if (from == BeltKind.Splitter)
        {
            (float along, float carried) = ClawLift.At(
                travel,
                RestAt(from) + below,
                height,
                isGateNext
            );
            return (along, carried, 0f);
        }

        if (from != BeltKind.Stacker)
        {
            return (travel, height, 0f);
        }

        (float stackAlong, float stackHeight, float degrees) = BasketFlip.StackAt(travel);
        float fallen = Math.Clamp(
            (travel - BasketFlip.LetsGoAt) / ((isGateNext ? LandsBeforeGateAt : LandsAt) - BasketFlip.LetsGoAt),
            0f,
            1f
        );
        return (
            stackAlong + ((travel - stackAlong) * fallen),
            stackHeight + ((height - stackHeight) * fallen * fallen),
            degrees * (1f - fallen)
        );
    }

    /// <summary>
    /// Returns the height of whatever items stand on in the middle of a piece.
    /// </summary>
    /// <param name="kind">The kind of piece, or null for a building.</param>
    public static float RestAt(BeltKind? kind)
    {
        return kind switch
        {
            null => BeltSizes.Surface,
            BeltKind.Stacker => BasketFlip.Floor,
            BeltKind.RotatingGrabber => TurntableTop,
            _ => PieceLooks.Middle(kind.Value) == PieceMiddle.Round ? HubItems : BeltSizes.Surface,
        };
    }

    /// <summary>
    /// Returns the height of an item that is not in a basket that tips.
    /// </summary>
    /// <param name="from">The kind of piece it comes from, or null for a building.</param>
    /// <param name="to">The kind of piece it goes to, or null for a building.</param>
    /// <param name="travel">How far it has come, from 0 to 1.</param>
    /// <param name="pile">How high the stack is that it lands on.</param>
    private static float HeightAt(
        BeltKind? from,
        BeltKind? to,
        float travel,
        float pile
    )
    {
        float off = Share(
            travel,
            1f - EdgeAt
        );
        float height = RestAt(from) + ((BeltSizes.Surface - RestAt(from)) * off);
        if (to != BeltKind.Stacker)
        {
            return height + ((RestAt(to) + pile - BeltSizes.Surface) * Share(
                travel,
                EdgeAt
            ));
        }

        float hop = Math.Max(
            0f,
            (travel - HopsAt) / (1f - HopsAt)
        );
        return height + ((BasketFlip.Floor + pile - BeltSizes.Surface) * hop) + (HopHeight * 4f * hop * (1f - hop));
    }

    /// <summary>
    /// Returns how much of an edge an item has behind it, from 0 to 1.
    /// </summary>
    /// <param name="travel">How far the item has come.</param>
    /// <param name="edge">How far it has come in the middle of the edge.</param>
    private static float Share(
        float travel,
        float edge
    )
    {
        return Math.Clamp(
            ((travel - edge) / EdgeWidth) + 0.5f,
            0f,
            1f
        );
    }
}
