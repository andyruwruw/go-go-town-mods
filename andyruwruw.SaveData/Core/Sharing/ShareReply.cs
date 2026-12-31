using System.Collections.Generic;
using System.Text.Json.Serialization;
using GoGoTownMods.SaveData.Core.Towns;

namespace GoGoTownMods.SaveData.Core.Sharing;

/// <summary>
/// A message from a guest to the host: a hello, the types they have too, something about importing the town, or a
/// message of another mod.
/// </summary>
internal sealed class ShareReply
{
    /// <summary>
    /// The guest's <see cref="ShareGreeting.Protocol"/>.
    /// </summary>
    public int Protocol { get; set; }

    /// <summary>
    /// The keys of the types that both have, once the guest's game uses the host's numbers for them.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string> Types { get; set; }

    /// <summary>
    /// The mods that have a <see cref="CoopChannel"/> on the guest's computer, sent with <see cref="Types"/>. Missing
    /// from versions before 1.2.0.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string> Channels { get; set; }

    /// <summary>
    /// Set when this message is about importing the town.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TownAsk Town { get; set; }

    /// <summary>
    /// A message of another mod. Only for a host that has sent its <see cref="HostMessage.Channels"/>, because versions
    /// before 1.2.0 take it for a hello.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ModMessage Mod { get; set; }

    /// <summary>
    /// Whether the guest only says that they have the mod, and waits for an answer.
    /// </summary>
    [JsonIgnore]
    public bool IsHello => Types == null && Town == null && Mod == null;
}
