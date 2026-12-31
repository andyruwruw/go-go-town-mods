using System.Collections.Generic;

namespace GoGoTownMods.ConveyorBelts.Core.Coop;

/// <summary>
/// A message from the host about a stretch of time on the belts. Each one goes on where the last one ended.
/// </summary>
internal sealed class BeltBatch
{
    /// <summary>
    /// True for the first message to a guest, who forgets everything before it.
    /// </summary>
    public bool IsStart { get; init; }

    /// <summary>
    /// The moment it starts at, like <see cref="BeltStep.At"/>.
    /// </summary>
    public double From { get; init; }

    /// <summary>
    /// The moment it ends at.
    /// </summary>
    public double To { get; init; }

    /// <summary>
    /// The moments at which something changes, oldest first.
    /// </summary>
    public List<BeltStep> Steps { get; init; } = new();
}
