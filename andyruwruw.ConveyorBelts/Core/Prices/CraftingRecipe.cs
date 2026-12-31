using System.Collections.Generic;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The way the game's producers make an item.
/// </summary>
public sealed class CraftingRecipe
{
    /// <summary>
    /// Creates a recipe.
    /// </summary>
    /// <param name="amount">How many of the item it makes at a time, at least 1.</param>
    /// <param name="ingredients">The items it takes for that.</param>
    public CraftingRecipe(
        int amount,
        params Ingredient[] ingredients
    )
    {
        Amount = amount;
        Ingredients = ingredients;
    }

    /// <summary>
    /// How many of the item it makes at a time.
    /// </summary>
    public int Amount { get; }

    /// <summary>
    /// The items it takes for that.
    /// </summary>
    public IReadOnlyList<Ingredient> Ingredients { get; }
}
