using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors.Types;
using Core.Recipes;
using GoGoTownMods.ConveyorBelts.Core;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// The game's recipes for items.
/// </summary>
public sealed class RecipeBook
{
    /// <summary>
    /// The recipes by the asset name of the item they make.
    /// </summary>
    private readonly Dictionary<string, CraftingRecipe> _recipes = new(StringComparer.Ordinal);

    /// <summary>
    /// Copies a recipe of the game.
    /// </summary>
    /// <param name="recipe">The recipe.</param>
    private static CraftingRecipe Copy(Recipe recipe)
    {
        return new CraftingRecipe(
            Math.Max(
                1,
                recipe.m_quantity
            ),
            recipe.m_inputs.Where(input => input.Item != null).Select(input => new Ingredient(
                input.Item.name,
                input.Quantity
            )).ToArray()
        );
    }

    /// <summary>
    /// Returns the recipe for an item, or null when nothing in the game makes it.
    /// </summary>
    /// <param name="item">The item's asset name.</param>
    public CraftingRecipe For(string item)
    {
        if (_recipes.Count == 0)
        {
            Read();
        }

        return _recipes.GetValueOrDefault(item);
    }

    /// <summary>
    /// Reads all recipes. Of several for one item, the first by name counts.
    /// </summary>
    private void Read()
    {
        IEnumerable<Recipe> recipes = Resources.FindObjectsOfTypeAll(Il2CppType.Of<Recipe>()).Select(asset => asset.Cast<Recipe>());
        foreach (Recipe recipe in recipes.OrderBy(
            recipe => recipe.name,
            StringComparer.Ordinal
        ))
        {
            ItemActorType made = recipe.m_output?.TryCast<ItemActorType>();
            if (made != null && recipe.m_inputs?.Length > 0)
            {
                _recipes.TryAdd(
                    made.name,
                    Copy(recipe)
                );
            }
        }
    }
}
