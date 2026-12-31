using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>What the pieces are made of.</summary>
public sealed class MaterialTests
{
    private const string Prefix = "ActorType_Item_";

    /// <summary>The recipes of the game for everything teleporters are made of, read from its files.</summary>
    private static readonly Dictionary<string, CraftingRecipe> Recipes = new()
    {
        ["PaperReam"] = Recipe(
            1,
            "2 Wood"
        ),
        ["ManaPot_Refined"] = Recipe(
            4,
            "1 ManaPot_Large"
        ),
        ["WoodBoards"] = Recipe(
            1,
            "2 PaperReam"
        ),
        ["WoodFrame"] = Recipe(
            1,
            "2 Planks"
        ),
        ["Planks"] = Recipe(
            1,
            "2 Wood"
        ),
        ["GlassPanes"] = Recipe(
            1,
            "2 GemDust"
        ),
        ["GemDust"] = Recipe(
            1,
            "2 Gem"
        ),
        ["Industry_Tier3_ReinforcedBrackets"] = Recipe(
            1,
            "2 GlassPanes, 2 WoodFrame"
        ),
        ["Industry_Tier3_EncabulatorCube"] = Recipe(
            1,
            "2 ManaPot_Refined, 2 WoodBoards"
        ),
    };

    private static CraftingRecipe Recipe(
        int amount,
        string ingredients
    )
    {
        return new CraftingRecipe(
            amount,
            Parse(ingredients)
        );
    }

    private static Ingredient[] Parse(string ingredients)
    {
        return ingredients.Split(", ").Select(ingredient => ingredient.Split(' ')).Select(parts => new Ingredient(
            Prefix + parts[1],
            int.Parse(parts[0])
        )).ToArray();
    }

    private static CraftingRecipe Find(string item)
    {
        return Recipes.GetValueOrDefault(item.Replace(
            Prefix,
            string.Empty
        ));
    }

    [Theory]
    [InlineData(BeltKind.Conveyor, "4 PaperReam, 1 Ingots_Metal")]
    [InlineData(BeltKind.Grabber, "4 PaperReam, 2 Ingots_Metal, 1 FishOil")]
    [InlineData(BeltKind.RotatingGrabber, "4 PaperReam, 4 Ingots_Metal, 1 FishOil")]
    [InlineData(BeltKind.SmartGrabber, "4 PaperReam, 2 Ingots_Metal, 1 FishOil, 1 ManaPot_Refined")]
    [InlineData(BeltKind.Sorter, "4 PaperReam, 3 WoodBoards, 1 Ingots_Metal")]
    [InlineData(BeltKind.RoundRobin, "4 PaperReam, 2 MetalBeams, 1 FishOil")]
    [InlineData(BeltKind.Stacker, "4 PaperReam, 1 WoodFrame, 4 ClothRoll, 1 FishOil")]
    [InlineData(BeltKind.Splitter, "4 PaperReam, 2 MetalBeams, 1 WoodFrame, 1 FishOil")]
    [InlineData(BeltKind.Teleporter, "4 ManaPot_Refined, 1 Industry_Tier3_ReinforcedBrackets, 1 Industry_Tier3_EncabulatorCube")]
    public void EachPieceHasItsOwnMaterials(
        BeltKind kind,
        string materials
    )
    {
        Assert.Equal(
            Parse(materials),
            BeltPrices.Default(kind).Materials
        );
    }

    [Fact]
    public void RawIngredientsAreWhatTheMaterialsAreMadeOf()
    {
        Assert.Equal(
            Parse("2 ManaPot_Large, 8 Gem, 16 Wood"),
            RawIngredients.Of(
                BeltPrices.Default(BeltKind.Teleporter).Materials,
                Find
            )
        );
    }

    [Fact]
    public void WithoutRecipesTheMaterialsStay()
    {
        Assert.Equal(
            BeltPrices.Default(BeltKind.Splitter).Materials,
            RawIngredients.Of(
                BeltPrices.Default(BeltKind.Splitter).Materials,
                _ => null
            )
        );
    }

    [Fact]
    public void RecipesThatNeedEachOtherDoNotGoOnForever()
    {
        var circle = new Dictionary<string, CraftingRecipe>
        {
            ["A"] = new(
                1,
                new Ingredient(
                    "B",
                    2
                )
            ),
            ["B"] = new(
                1,
                new Ingredient(
                    "A",
                    1
                )
            ),
        };

        Assert.Equal(
            new[]
            {
                new Ingredient(
                    "B",
                    2
                ),
            },
            RawIngredients.Of(
                new[]
                {
                    new Ingredient(
                        "A",
                        1
                    ),
                },
                circle.GetValueOrDefault
            )
        );
    }

    [Theory]
    [InlineData(100, "4 PaperReam, 1 Ingots_Metal")]
    [InlineData(300, "12 PaperReam, 3 Ingots_Metal")]
    [InlineData(50, "2 PaperReam, 1 Ingots_Metal")]
    [InlineData(1, "1 PaperReam, 1 Ingots_Metal")]
    public void PlayersCanChangeTheAmounts(
        int percent,
        string materials
    )
    {
        Assert.Equal(
            Parse(materials),
            BeltPrices.Scale(
                BeltPrices.Default(BeltKind.Conveyor).Materials,
                percent
            )
        );
    }

    [Fact]
    public void WithNoPercentThereAreNoMaterials()
    {
        Assert.Empty(BeltPrices.Scale(
            BeltPrices.Default(BeltKind.Teleporter).Materials,
            0
        ));
    }
}
