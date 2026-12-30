using System.Collections.Generic;

namespace GoGoTownMods.SaveData.Core.Props;

/// <summary>
/// The mod saved data that holds everything of one mod that stands in a town.
/// </summary>
internal sealed class ActorsData
{
    /// <summary>
    /// The key it is stored under, next to the mod's own data.
    /// </summary>
    public const string Key = "actors";

    /// <summary>
    /// Everything that stands in the town, also of types the mod no longer has.
    /// </summary>
    public List<ActorRecord> Actors { get; set; } = new();
}
