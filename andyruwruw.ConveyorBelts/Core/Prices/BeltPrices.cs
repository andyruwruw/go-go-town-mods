using System;
using System.Collections.Generic;
using System.Linq;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// Default prices of the pieces, and how far the player can change them.
/// </summary>
public static class BeltPrices
{
    /// <summary>
    /// The fewest coins a piece can cost.
    /// </summary>
    public const int MinCoins = 10;

    /// <summary>
    /// The most building materials a piece can cost, in percent of its default.
    /// </summary>
    public const int MaxMaterialPercent = 300;

    /// <summary>
    /// The most coins a piece can cost, as a multiple of its default.
    /// </summary>
    private const int MaxMultiple = 5;

    /// <summary>
    /// Returns the default price of a piece.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    public static Cost Default(BeltKind kind)
    {
        return kind switch
        {
            BeltKind.Conveyor => new Cost(
                50,
                new Ingredient(
                    Goods.PaperReam,
                    4
                ),
                new Ingredient(
                    Goods.Metal,
                    1
                )
            ),
            BeltKind.Grabber => new Cost(
                150,
                new Ingredient(
                    Goods.PaperReam,
                    4
                ),
                new Ingredient(
                    Goods.Metal,
                    2
                ),
                new Ingredient(
                    Goods.YumGrease,
                    1
                )
            ),
            BeltKind.RotatingGrabber => new Cost(
                200,
                new Ingredient(
                    Goods.PaperReam,
                    4
                ),
                new Ingredient(
                    Goods.Metal,
                    4
                ),
                new Ingredient(
                    Goods.YumGrease,
                    1
                )
            ),
            BeltKind.SmartGrabber => new Cost(
                250,
                new Ingredient(
                    Goods.PaperReam,
                    4
                ),
                new Ingredient(
                    Goods.Metal,
                    2
                ),
                new Ingredient(
                    Goods.YumGrease,
                    1
                ),
                new Ingredient(
                    Goods.RefinedMana,
                    1
                )
            ),
            BeltKind.Sorter => new Cost(
                400,
                new Ingredient(
                    Goods.PaperReam,
                    4
                ),
                new Ingredient(
                    Goods.FiberBoards,
                    3
                ),
                new Ingredient(
                    Goods.Metal,
                    1
                )
            ),
            BeltKind.RoundRobin => new Cost(
                300,
                new Ingredient(
                    Goods.PaperReam,
                    4
                ),
                new Ingredient(
                    Goods.MetalBeams,
                    2
                ),
                new Ingredient(
                    Goods.YumGrease,
                    1
                )
            ),
            BeltKind.Stacker => new Cost(
                300,
                new Ingredient(
                    Goods.PaperReam,
                    4
                ),
                new Ingredient(
                    Goods.WoodFrame,
                    1
                ),
                new Ingredient(
                    Goods.Fabric,
                    4
                ),
                new Ingredient(
                    Goods.YumGrease,
                    1
                )
            ),
            BeltKind.Splitter => new Cost(
                300,
                new Ingredient(
                    Goods.PaperReam,
                    4
                ),
                new Ingredient(
                    Goods.MetalBeams,
                    2
                ),
                new Ingredient(
                    Goods.WoodFrame,
                    1
                ),
                new Ingredient(
                    Goods.YumGrease,
                    1
                )
            ),
            BeltKind.Teleporter => new Cost(
                750,
                new Ingredient(
                    Goods.RefinedMana,
                    4
                ),
                new Ingredient(
                    Goods.ReinforcedBrackets,
                    1
                ),
                new Ingredient(
                    Goods.EncabulatorCube,
                    1
                )
            ),
            _ => throw new ArgumentOutOfRangeException(
                nameof(kind),
                kind,
                null
            ),
        };
    }

    /// <summary>
    /// Returns the most coins a piece can cost.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    public static int MaxCoins(BeltKind kind)
    {
        return Default(kind).Coins * MaxMultiple;
    }

    /// <summary>
    /// Returns a percentage of the materials, at least one of each. With 0 percent there are none.
    /// </summary>
    /// <param name="materials">The materials at 100 percent.</param>
    /// <param name="percent">The player's setting.</param>
    public static Ingredient[] Scale(
        IEnumerable<Ingredient> materials,
        int percent
    )
    {
        return percent <= 0 ? Array.Empty<Ingredient>() : materials.Select(material => new Ingredient(
            material.Item,
            Math.Max(
                1,
                (int)Math.Round(
                    material.Amount * percent / 100.0,
                    MidpointRounding.AwayFromZero
                )
            )
        )).ToArray();
    }
}
