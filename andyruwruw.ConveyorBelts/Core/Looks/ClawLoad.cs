namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// Items as the claw of a splitter sees them, in cells.
/// </summary>
public readonly struct ClawLoad
{
    /// <summary>
    /// How far they are in front of the middle of the splitter.
    /// </summary>
    public float Along { get; init; }

    /// <summary>
    /// Height of the top of the highest one.
    /// </summary>
    public float Top { get; init; }

    /// <summary>
    /// Height of one item.
    /// </summary>
    public float Thickness { get; init; }

    /// <summary>
    /// How far the highest one reaches from its middle to the fingers.
    /// </summary>
    public float Radius { get; init; }
}
