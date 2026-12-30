using System.Text.Json.Serialization;

namespace GoGoTownMods.SaveData.Core.Towns;

/// <summary>
/// A message from the host to a guest who is importing the town: one block of it, or the reason it can't be sent.
/// </summary>
internal sealed class TownPart
{
    /// <summary>
    /// The <see cref="TownAsk.Import"/> this answers.
    /// </summary>
    public int Import { get; set; }

    /// <summary>
    /// The reason the town can't be sent, or <see cref="TownProblem.None"/>.
    /// </summary>
    public TownProblem Problem { get; set; }

    /// <summary>
    /// The block's place in the town, counted from 0.
    /// </summary>
    public int Number { get; set; }

    /// <summary>
    /// Number of blocks the whole town has.
    /// </summary>
    public int Count { get; set; }

    /// <summary>
    /// The block itself.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public byte[] Data { get; set; }
}
