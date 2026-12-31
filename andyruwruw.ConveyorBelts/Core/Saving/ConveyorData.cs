using System.Collections.Generic;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// Mod saved data for one town.
///
/// Saves contain the member names, here and in <see cref="BeltState"/>. Renaming one loses its data unless an
/// <c>Upgrade</c> passed to SaveData converts it.
/// </summary>
public sealed class ConveyorData
{
    /// <summary>
    /// The items on the pieces by actor ID, only for pieces that carry something.
    /// </summary>
    public Dictionary<int, BeltState> Pieces { get; set; } = new();
}
