using System.Collections.Generic;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The price of a piece in coins and building materials.
/// </summary>
public sealed class Cost
{
    /// <summary>
    /// Creates a price.
    /// </summary>
    /// <param name="coins">Number of coins.</param>
    /// <param name="materials">The building materials.</param>
    public Cost(
        int coins,
        params Ingredient[] materials
    )
    {
        Coins = coins;
        Materials = materials;
    }

    /// <summary>
    /// Number of coins.
    /// </summary>
    public int Coins { get; }

    /// <summary>
    /// The building materials.
    /// </summary>
    public IReadOnlyList<Ingredient> Materials { get; }
}
