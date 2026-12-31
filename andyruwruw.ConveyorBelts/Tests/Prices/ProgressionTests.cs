using System;
using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>Coins and EGO tiers.</summary>
public sealed class ProgressionTests
{
    [Fact]
    public void EveryPieceIsUnlockedByExactlyOnePackage()
    {
        List<BeltKind> unlocked = TechPlan.Packages.SelectMany(package => package.Unlocks).ToList();

        Assert.Equal(
            Enum.GetValues<BeltKind>().OrderBy(kind => kind),
            unlocked.OrderBy(kind => kind)
        );
        Assert.Equal(
            TechPlan.Packages.Count,
            TechPlan.Packages.Select(package => package.Key).Distinct().Count()
        );
    }

    [Fact]
    public void ConveyorAndGrabberUnlockTogetherAndFirst()
    {
        TechPackage first = TechPlan.Packages[0];

        Assert.Contains(
            BeltKind.Conveyor,
            first.Unlocks
        );
        Assert.Contains(
            BeltKind.Grabber,
            first.Unlocks
        );
        Assert.All(
            TechPlan.Packages.Where(package => package != first),
            package => Assert.True(package.Tier > first.Tier)
        );
    }

    [Theory]
    [InlineData(140, 100, 140)]
    [InlineData(143, 100, 143)]
    [InlineData(140, 50, 70)]
    [InlineData(140, 300, 420)]
    [InlineData(143, 110, 155)]
    [InlineData(5, 10, 5)]
    public void EgoPriceScalesInStepsAndIsNeverFree(
        int usual,
        int percent,
        int expected
    )
    {
        Assert.Equal(
            expected,
            TechPlan.Scale(
                usual,
                percent
            )
        );
    }

    [Fact]
    public void DefaultPricesAreWithinWhatPlayersCanSet()
    {
        Assert.All(
            Enum.GetValues<BeltKind>(),
            kind =>
            {
                Assert.InRange(
                    BeltPrices.Default(kind).Coins,
                    BeltPrices.MinCoins,
                    BeltPrices.MaxCoins(kind)
                );
                Assert.NotEmpty(BeltPrices.Default(kind).Materials);
            }
        );
    }

    [Fact]
    public void EveryPieceUnlocksOnceItsMaterialsCanBeMade()
    {
        // The tier of the package that sells the recipe, from 0. The factory for the last two comes with Challenge 8,
        // which also opens tier 8.
        var tiers = new Dictionary<string, int>
        {
            [Goods.PaperReam] = 0,
            [Goods.Metal] = 0,
            [Goods.YumGrease] = 1,
            [Goods.FiberBoards] = 2,
            [Goods.WoodFrame] = 2,
            [Goods.MetalBeams] = 2,
            [Goods.RefinedMana] = 3,
            [Goods.Fabric] = 3,
            [Goods.ReinforcedBrackets] = 8,
            [Goods.EncabulatorCube] = 8,
        };

        Assert.All(
            TechPlan.Packages.SelectMany(package => package.Unlocks.Select(kind => (package.Tier, Kind: kind))),
            unlock => Assert.All(
                BeltPrices.Default(unlock.Kind).Materials,
                material => Assert.True(
                    tiers[material.Item] <= unlock.Tier,
                    $"{unlock.Kind} needs {material.Item}"
                )
            )
        );
    }

    [Theory]
    [InlineData(BeltKind.Conveyor, 4, 70, 10, 140)]
    [InlineData(BeltKind.Grabber, 2, 70, 10, 140)]
    [InlineData(BeltKind.RotatingGrabber, 2, 100, 10, 200)]
    [InlineData(BeltKind.Sorter, 2, 100, 10, 200)]
    [InlineData(BeltKind.RoundRobin, 2, 100, 10, 200)]
    [InlineData(BeltKind.Stacker, 2, 120, 10, 240)]
    [InlineData(BeltKind.Splitter, 2, 120, 10, 240)]
    [InlineData(BeltKind.SmartGrabber, 2, 120, 10, 240)]
    [InlineData(BeltKind.Teleporter, 2, 300, 30, 600)]
    public void EachPieceHasItsAmountAndEgoPrice(
        BeltKind kind,
        int amount,
        int cost,
        int increase,
        int maxCost
    )
    {
        TechPackage package = TechPlan.Packages.Single(package => package.Unlocks.Contains(kind));

        Assert.Equal(
            (amount, cost, increase, maxCost),
            (TechPlan.Amount(kind), package.Cost, package.Increase, package.Cost * TechPlan.MaxMultiple)
        );
    }
}
