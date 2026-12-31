namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The place of a claw and how far it is open, in cells.
/// </summary>
public readonly struct ClawPose
{
    /// <summary>
    /// Creates a pose.
    /// </summary>
    /// <param name="along">How far the claw is in front of the middle of the splitter.</param>
    /// <param name="height">Height of the joints of its fingers.</param>
    /// <param name="opening">How far the tips of its fingers are from its middle.</param>
    public ClawPose(
        float along,
        float height,
        float opening
    )
    {
        Along = along;
        Height = height;
        Opening = opening;
    }

    /// <summary>
    /// How far the claw is in front of the middle of the splitter.
    /// </summary>
    public float Along { get; }

    /// <summary>
    /// Height of the joints of its fingers.
    /// </summary>
    public float Height { get; }

    /// <summary>
    /// How far the tips of its fingers are from its middle.
    /// </summary>
    public float Opening { get; }
}
