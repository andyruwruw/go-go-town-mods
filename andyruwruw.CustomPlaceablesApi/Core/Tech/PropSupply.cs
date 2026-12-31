using System.Collections.Generic;

namespace GoGoTownMods.CustomPlaceables.Core.Tech;

/// <summary>
/// How many of a prop the running town may have, and what more of them cost. The host sends it to guests as it is, so
/// the member names are part of the messages.
/// </summary>
internal sealed class PropSupply
{
    /// <summary>
    /// A prop without a limit, of which nobody can buy more.
    /// </summary>
    public static readonly PropSupply Unlimited = new();

    /// <summary>
    /// Works out what a town has of a prop.
    /// </summary>
    /// <param name="packages">
    /// The number of them in each package the town has bought, or null when packages don't matter.
    /// </param>
    /// <param name="offer">The offer to buy more, or null when there is none.</param>
    /// <param name="purchases">How often the town has bought more.</param>
    public static PropSupply Of(
        IReadOnlyList<int> packages,
        RebuyOffer offer,
        int purchases
    )
    {
        return packages == null ? Unlimited : new PropSupply
        {
            Limit = Supply.Limit(
                packages,
                offer == null ? 0 : purchases,
                offer?.Amount ?? 0
            ),
            Amount = offer?.Amount ?? 0,
            Price = offer?.PriceAfter(purchases) ?? 0,
            Purchases = purchases,
        };
    }

    /// <summary>
    /// How many can stand in the town at once, or null when there is no limit.
    /// </summary>
    public int? Limit { get; set; }

    /// <summary>
    /// How many one purchase adds, or 0 when none are for sale.
    /// </summary>
    public int Amount { get; set; }

    /// <summary>
    /// The price of the next purchase in EGO.
    /// </summary>
    public int Price { get; set; }

    /// <summary>
    /// How often the town has bought more.
    /// </summary>
    public int Purchases { get; set; }

    /// <summary>
    /// True when another one says the same.
    /// </summary>
    /// <param name="other">The other one.</param>
    public bool IsSameAs(PropSupply other)
    {
        return Limit == other.Limit
            && Amount == other.Amount
            && Price == other.Price
            && Purchases == other.Purchases;
    }
}
