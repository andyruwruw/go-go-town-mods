using System;
using System.Collections.Generic;
using System.Linq;

namespace GoGoTownMods.CustomPlaceables.Core.Tech;

/// <summary>
/// Fits mods' packages into the game's tech tree, whose tiers and prices are only known while the game runs.
/// </summary>
internal static class TechPrices
{
    /// <summary>
    /// The price in EGO when the game has no package to compare with.
    /// </summary>
    private const int Fallback = 5;

    /// <summary>
    /// Returns the position of a tier in the tree, or of the last one in a tree with fewer tiers.
    /// </summary>
    /// <param name="tier">The tier a mod asked for, from 1.</param>
    /// <param name="tierCount">Number of tiers in the tech tree, at least 1.</param>
    public static int IndexOf(
        int tier,
        int tierCount
    )
    {
        return Math.Clamp(
            tier - 1,
            0,
            tierCount - 1
        );
    }

    /// <summary>
    /// Returns the usual price in a tier, which is the median of the game's own packages there.
    ///
    /// For an empty tier it uses the closest lower one with packages, or else the closest higher one.
    /// </summary>
    /// <param name="pricesByTier">The prices of the game's packages in EGO, by tier.</param>
    /// <param name="index">Position of the tier, from 0.</param>
    public static int UsualIn(
        IReadOnlyList<IReadOnlyList<int>> pricesByTier,
        int index
    )
    {
        IReadOnlyList<int> prices = Enumerable.Range(
            0,
            pricesByTier.Count
        )
            .OrderBy(other => other > index)
            .ThenBy(other => Math.Abs(other - index))
            .Select(other => pricesByTier[other])
            .FirstOrDefault(inTier => inTier.Count > 0);
        return prices == null ? Fallback : prices.OrderBy(price => price).ElementAt(prices.Count / 2);
    }
}
