using System;
using System.Collections.Generic;
using GoGoTownMods.CustomPlaceables.Core.Tech;
using Xunit;

namespace GoGoTownMods.Tests.CustomPlaceablesApi.Tech;

/// <summary>Where packages go in the tech tree and what they cost.</summary>
public sealed class TechPricesTests
{
    [Theory]
    [InlineData(1, 0)]
    [InlineData(3, 2)]
    [InlineData(4, 3)]
    [InlineData(99, 3)]
    [InlineData(0, 0)]
    public void Tier_StaysInsideTheTree(
        int tier,
        int expected
    )
    {
        Assert.Equal(
            expected,
            TechPrices.IndexOf(
                tier,
                4
            )
        );
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 20)]
    [InlineData(2, 90)]
    [InlineData(3, 90)]
    public void UsualPrice_IsTheMedian_OrFromTheClosestLowerTier(
        int tier,
        int expected
    )
    {
        var prices = new List<int[]>
        {
            new[] { 30, 10, 20 },
            Array.Empty<int>(),
            new[] { 90 },
            Array.Empty<int>(),
        };

        Assert.Equal(
            expected,
            TechPrices.UsualIn(
                prices,
                tier
            )
        );
    }

    [Fact]
    public void UsualPrice_ComesFromAHigherTier_WhenThereIsNoLowerOne()
    {
        var prices = new List<int[]>
        {
            Array.Empty<int>(),
            new[] { 40 },
            new[] { 90 },
        };

        Assert.Equal(
            40,
            TechPrices.UsualIn(
                prices,
                0
            )
        );
    }

    [Fact]
    public void UsualPrice_HasAFallback_WhenTheTreeIsEmpty()
    {
        Assert.Equal(
            5,
            TechPrices.UsualIn(
                new List<int[]>(),
                0
            )
        );
    }
}
