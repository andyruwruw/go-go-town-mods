namespace GoGoTownMods.SaveData.Core.Towns;

/// <summary>
/// A message from a guest who is importing the host's town: asks for it, or says how much has arrived.
/// </summary>
internal sealed class TownAsk
{
    /// <summary>
    /// The number of the import this message belongs to, so leftovers of an earlier one are recognized.
    /// </summary>
    public int Import { get; set; }

    /// <summary>
    /// The first block the guest doesn't have yet. The same number twice means that something got lost.
    /// </summary>
    public int Next { get; set; }
}
