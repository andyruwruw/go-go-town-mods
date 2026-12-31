using System;
using System.Collections.Generic;
using System.Linq;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// Breaks crafted materials down to what is gathered in the town, such as wood instead of paper.
/// </summary>
public static class RawIngredients
{
    /// <summary>
    /// Makes up for rounding errors, so that three thirds are not more than one.
    /// </summary>
    private const double Tolerance = 1e-6;

    /// <summary>
    /// Returns the raw ingredients that all materials together are made of. Parts of an item are rounded up, once for
    /// each raw ingredient.
    /// </summary>
    /// <param name="materials">The materials.</param>
    /// <param name="recipeFor">Returns the recipe for an item's asset name, or null for a raw one.</param>
    public static IReadOnlyList<Ingredient> Of(
        IEnumerable<Ingredient> materials,
        Func<string, CraftingRecipe> recipeFor
    )
    {
        var order = new List<string>();
        var amounts = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (Ingredient material in materials)
        {
            Add(
                material.Item,
                material.Amount,
                recipeFor,
                new HashSet<string>(StringComparer.Ordinal),
                order,
                amounts
            );
        }

        return order.ConvertAll(item => new Ingredient(
            item,
            (int)Math.Ceiling(amounts[item] - Tolerance)
        ));
    }

    /// <summary>
    /// Adds what an item is made of to the totals, or the item itself when it is raw.
    /// </summary>
    /// <param name="item">The item's asset name.</param>
    /// <param name="amount">How many of it.</param>
    /// <param name="recipeFor">Returns the recipe for an item's asset name, or null for a raw one.</param>
    /// <param name="making">The items this one is for. A recipe that needs one of them would never end.</param>
    /// <param name="order">The raw ingredients in the order they came up.</param>
    /// <param name="amounts">How many of each are needed so far.</param>
    private static void Add(
        string item,
        double amount,
        Func<string, CraftingRecipe> recipeFor,
        HashSet<string> making,
        List<string> order,
        Dictionary<string, double> amounts
    )
    {
        CraftingRecipe recipe = recipeFor(item);
        if (recipe == null || recipe.Ingredients.Any(ingredient => ingredient.Item == item || making.Contains(ingredient.Item)))
        {
            if (!amounts.ContainsKey(item))
            {
                order.Add(item);
            }

            amounts[item] = amounts.GetValueOrDefault(item) + amount;
            return;
        }

        making.Add(item);
        foreach (Ingredient ingredient in recipe.Ingredients)
        {
            Add(
                ingredient.Item,
                amount / recipe.Amount * ingredient.Amount,
                recipeFor,
                making,
                order,
                amounts
            );
        }

        making.Remove(item);
    }
}
