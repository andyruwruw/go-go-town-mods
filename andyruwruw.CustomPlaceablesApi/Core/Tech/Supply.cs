using System;
using System.Collections.Generic;

namespace GoGoTownMods.CustomPlaceables.Core.Tech;

/// <summary>
/// Counts how many of a prop a town may have.
/// </summary>
internal static class Supply
{
    /// <summary>
    /// Returns how many of a prop can stand in the town at once, or null when there is no limit.
    /// </summary>
    /// <param name="packages">
    /// The number of them in each package the town has bought. A negative one stands for no limit, as in the game.
    /// </param>
    /// <param name="purchases">How often the town has bought more.</param>
    /// <param name="amount">How many each of those purchases added.</param>
    public static int? Limit(
        IEnumerable<int> packages,
        int purchases,
        int amount
    )
    {
        long total = (long)purchases * amount;
        foreach (int quantity in packages)
        {
            if (quantity < 0)
            {
                return null;
            }

            total += quantity;
        }

        return (int)Math.Min(
            total,
            int.MaxValue
        );
    }
}
