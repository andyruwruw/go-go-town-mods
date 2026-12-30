using System.Collections.Generic;
using System.Text.Json.Serialization;
using GoGoTownMods.SaveData.Core.Towns;

namespace GoGoTownMods.SaveData.Core.Sharing;

/// <summary>
/// A message from a guest to the host: a hello, the types they have too, or something about importing the town.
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
    /// Set when this message is about importing the town.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TownAsk Town { get; set; }

    /// <summary>
    /// Whether the guest only says that they have the mod, and waits for an answer.
    /// </summary>
    [JsonIgnore]
    public bool IsHello => Types == null && Town == null;
}
