using System;
using GoGoTownMods.CustomPlaceables.Core.Tech;
using Xunit;

namespace GoGoTownMods.Tests.CustomPlaceablesApi.Tech;

/// <summary>How many of a prop a town may have, and what more of them cost.</summary>
public sealed class RebuyTests
{
    [Theory]
    [InlineData(0, 15)]
    [InlineData(1, 20)]
    [InlineData(9, 60)]
    [InlineData(10, 65)]
    [InlineData(1000000000, 65)]
    public void EachPurchaseCostsMore_UpToTheHighestPrice(
        int purchases,
        int expected
    )
    {
        var offer = new RebuyOffer(
            8,
            15,
            5,
            65
        );

        Assert.Equal(
            expected,
            offer.PriceAfter(purchases)
        );
    }

    [Theory]
    [InlineData(0, 0, 30)]
    [InlineData(0, 100, 30)]
    [InlineData(0, 10, 30)]
    [InlineData(5, 0, 130)]
    [InlineData(5, 10, 30)]
    public void PriceStaysTheSameWithoutAnIncrease_AndHasNoLimitWithoutAHighestPrice(
        int increase,
        int maxCost,
        int expected
    )
    {
        var offer = new RebuyOffer(
            1,
            30,
            increase,
            maxCost
        );

        Assert.Equal(
            expected,
            offer.PriceAfter(20)
        );
    }

    [Theory]
    [InlineData(0, 10, 0, 0)]
    [InlineData(1, -1, 0, 0)]
    [InlineData(1, 10, -1, 0)]
    [InlineData(1, 10, 0, -1)]
    public void OffersThatMakeNoSenseAreRefused(
        int amount,
        int cost,
        int increase,
        int maxCost
    )
    {
        Assert.Throws<ArgumentException>(() => new RebuyOffer(
            amount,
            cost,
            increase,
            maxCost
        ));
    }

    [Theory]
    [InlineData(new int[0], 0, 0)]
    [InlineData(new[] { 16 }, 0, 16)]
    [InlineData(new[] { 16 }, 3, 40)]
    [InlineData(new[] { 16, 4 }, 1, 28)]
    public void ATownMayHaveWhatItsPackagesAndPurchasesAddUpTo(
        int[] packages,
        int purchases,
        int expected
    )
    {
        Assert.Equal(
            expected,
            Supply.Limit(
                packages,
                purchases,
                8
            )
        );
    }

    [Fact]
    public void OnePackageWithoutALimitIsEnough()
    {
        Assert.Null(Supply.Limit(
            new[] { 16, -1 },
            2,
            8
        ));
    }

    [Fact]
    public void ManyPurchasesDoNotOverflow()
    {
        Assert.Equal(
            int.MaxValue,
            Supply.Limit(
                new[] { 1 },
                int.MaxValue,
                8
            )
        );
    }
}
