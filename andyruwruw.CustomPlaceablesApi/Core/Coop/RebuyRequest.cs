namespace GoGoTownMods.CustomPlaceables.Core.Coop;

/// <summary>
/// A guest's message to the host that one of their players wants to buy more of a prop.
/// </summary>
internal sealed class RebuyRequest
{
    /// <summary>
    /// The actor ID of the player who buys it.
    /// </summary>
    public int PlayerId { get; set; }

    /// <summary>
    /// The key of the prop.
    /// </summary>
    public string Prop { get; set; }
}
