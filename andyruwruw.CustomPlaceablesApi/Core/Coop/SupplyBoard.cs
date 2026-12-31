using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.CustomPlaceables.Core.Tech;

namespace GoGoTownMods.CustomPlaceables.Core.Coop;

/// <summary>
/// The supplies of all props in the host's town, as guests know them. The host uses it to send only what has changed,
/// and a guest keeps what the host has sent.
/// </summary>
internal sealed class SupplyBoard
{
    /// <summary>
    /// How many props fit in one message.
    /// </summary>
    private const int PropsPerMessage = 100;

    /// <summary>
    /// The supplies by the key of the prop.
    /// </summary>
    private readonly Dictionary<string, PropSupply> _supplies = new();

    /// <summary>
    /// Splits supplies into messages.
    /// </summary>
    /// <param name="supplies">The supplies by the key of the prop.</param>
    private static List<Dictionary<string, PropSupply>> Split(IEnumerable<KeyValuePair<string, PropSupply>> supplies)
    {
        return supplies.Chunk(PropsPerMessage).Select(part => part.ToDictionary(
            supply => supply.Key,
            supply => supply.Value
        )).ToList();
    }

    /// <summary>
    /// Returns the supply of a prop. A prop nobody has said anything about has no limit.
    /// </summary>
    /// <param name="key">The key of the prop.</param>
    public PropSupply Of(string key)
    {
        return _supplies.GetValueOrDefault(key) ?? PropSupply.Unlimited;
    }

    /// <summary>
    /// Returns everything, in as many messages as it takes, for a guest who has just joined.
    /// </summary>
    public List<Dictionary<string, PropSupply>> All()
    {
        return Split(_supplies);
    }

    /// <summary>
    /// Takes in how things are now, and returns what has changed, in as many messages as it takes.
    /// </summary>
    /// <param name="now">The supplies of all props by their key.</param>
    public List<Dictionary<string, PropSupply>> Update(IEnumerable<KeyValuePair<string, PropSupply>> now)
    {
        List<KeyValuePair<string, PropSupply>> changed = now.Where(supply => !supply.Value.IsSameAs(Of(supply.Key))).ToList();
        changed.ForEach(supply => _supplies[supply.Key] = supply.Value);
        return Split(changed);
    }

    /// <summary>
    /// Takes in a message, and returns the props of which more were bought since the last one.
    /// </summary>
    /// <param name="message">The supplies that have changed.</param>
    public List<string> Take(Dictionary<string, PropSupply> message)
    {
        List<string> bought = message.Keys
            .Where(key => _supplies.TryGetValue(
                key,
                out PropSupply before
            ) && message[key].Purchases > before.Purchases)
            .ToList();
        foreach (KeyValuePair<string, PropSupply> supply in message)
        {
            _supplies[supply.Key] = supply.Value;
        }

        return bought;
    }

    /// <summary>
    /// Forgets the last town.
    /// </summary>
    public void Clear()
    {
        _supplies.Clear();
    }
}
