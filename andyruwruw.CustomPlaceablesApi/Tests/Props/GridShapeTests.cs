using System;
using GoGoTownMods.CustomPlaceables.Core.Props;
using Xunit;

namespace GoGoTownMods.Tests.CustomPlaceablesApi.Props;

/// <summary>The cells of a rectangle.</summary>
public sealed class GridShapeTests
{
    [Fact]
    public void ARectangle_StartsAtItsOwnCell()
    {
        Assert.Equal(
            new[] { (0, 0), (1, 0), (0, 1), (1, 1), (0, 2), (1, 2) },
            GridShape.Rectangle(
                2,
                3
            )
        );
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, 2)]
    public void ARectangleWithoutCells_IsRefused(
        int width,
        int depth
    )
    {
        Assert.Throws<ArgumentException>(() => GridShape.Rectangle(
            width,
            depth
        ));
    }
}
