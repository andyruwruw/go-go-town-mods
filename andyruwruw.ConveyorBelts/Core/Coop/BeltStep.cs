using System.Collections.Generic;

namespace GoGoTownMods.ConveyorBelts.Core.Coop;

/// <summary>
/// All changes of one moment.
/// </summary>
internal sealed class BeltStep
{
    /// <summary>
    /// The moment, as the number of cells that an item at normal speed has moved since the host started to count.
    /// </summary>
    public double At { get; init; }

    /// <summary>
    /// The changes, in the order they have to be made.
    /// </summary>
    public List<PieceChange> Changes { get; init; } = new();
}
