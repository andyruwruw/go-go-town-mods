using System.Collections.Generic;

namespace GoGoTownMods.CustomPlaceables.Core.Saving;

/// <summary>
/// The mod saved data of this mod: what a town has bought.
/// </summary>
internal sealed class PlaceablesData
{
    /// <summary>
    /// The keys of the bought tech packages, also of mods that are missing at the moment.
    /// </summary>
    public HashSet<string> Packages { get; set; } = new();

    /// <summary>
    /// How often more of a prop was bought, by the prop's key, also of mods that are missing at the moment.
    /// </summary>
    public Dictionary<string, int> Rebuys { get; set; } = new();
}
