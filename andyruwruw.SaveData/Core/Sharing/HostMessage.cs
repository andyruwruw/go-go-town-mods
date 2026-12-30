using System.Collections.Generic;
using System.Text.Json.Serialization;
using GoGoTownMods.SaveData.Core.Towns;

namespace GoGoTownMods.SaveData.Core.Sharing;

/// <summary>
/// A message from the host to a guest: the props mods added, or a piece of the town the guest is importing.
/// </summary>
internal sealed class HostMessage
{
    /// <summary>
    /// The answer to a hello: the numbers the host's game uses for the props of mods, by their key.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, int> Types { get; set; }

    /// <summary>
    /// A block of the host's town, for a guest who imports it.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TownPart Town { get; set; }
}
