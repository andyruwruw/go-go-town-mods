using System;

namespace GoGoTownMods.CustomPlaceables.Core.Tech;

/// <summary>
/// The offer to buy more of a prop for EGO, once a package gave the town the first ones.
/// </summary>
internal sealed class RebuyOffer
{
    /// <summary>
    /// The price of the first purchase in EGO.
    /// </summary>
    private readonly int _cost;

    /// <summary>
    /// How much more each further purchase costs.
    /// </summary>
    private readonly int _increase;

    /// <summary>
    /// The price at which it stops going up, or 0 for never.
    /// </summary>
    private readonly int _maxCost;

    /// <summary>
    /// Creates an offer, or throws when a number makes no sense.
    /// </summary>
    /// <param name="amount">How many of the prop one purchase adds, at least 1.</param>
    /// <param name="cost">The price of the first purchase in EGO.</param>
    /// <param name="increase">How much more each further purchase costs.</param>
    /// <param name="maxCost">The price at which it stops going up, or 0 for never.</param>
    public RebuyOffer(
        int amount,
        int cost,
        int increase,
        int maxCost
    )
    {
        if (amount < 1 || cost < 0 || increase < 0 || maxCost < 0)
        {
            throw new ArgumentException($"A rebuy needs an amount of at least 1 and no negative prices, not {amount} for {cost} + {increase} up to {maxCost}.");
        }

        Amount = amount;
        _cost = cost;
        _increase = increase;
        _maxCost = maxCost;
    }

    /// <summary>
    /// How many of the prop one purchase adds.
    /// </summary>
    public int Amount { get; }

    /// <summary>
    /// Returns the price of the next purchase in EGO.
    /// </summary>
    /// <param name="purchases">How often the town has bought it already.</param>
    public int PriceAfter(int purchases)
    {
        long price = _cost + ((long)_increase * purchases);
        return (int)Math.Min(
            price,
            _maxCost > 0 ? Math.Max(
                _cost,
                _maxCost
            ) : int.MaxValue
        );
    }
}
