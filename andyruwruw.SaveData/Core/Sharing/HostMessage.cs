using System.Collections.Generic;
using System.Text.Json.Serialization;
using GoGoTownMods.SaveData.Core.Towns;

namespace GoGoTownMods.SaveData.Core.Sharing;

/// <summary>
/// A message from the host to a guest: the props mods added, a piece of the town the guest is importing, or a message
/// of another mod.
/// </summary>
internal sealed class HostMessage
{
    /// <summary>
    /// The answer to a hello: the numbers the host's game uses for the props of mods, by their key.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, int> Types { get; set; }

    /// <summary>
    /// The mods that have a <see cref="CoopChannel"/> on the host, sent with <see cref="Types"/>. Missing from versions
    /// before 1.2.0.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string> Channels { get; set; }

    /// <summary>
    /// A block of the host's town, for a guest who imports it.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TownPart Town { get; set; }

    /// <summary>
    /// A message of another mod.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ModMessage Mod { get; set; }
}
