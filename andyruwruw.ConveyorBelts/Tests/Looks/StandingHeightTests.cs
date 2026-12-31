using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

public class StandingHeightTests
{
    private static readonly PieceShape Shape = new(new[]
    {
        new SideShape(
            SideEnd.Straight,
            BeltSizes.StraightReach
        ),
        new SideShape(
            SideEnd.Closed,
            BeltSizes.HalfRails
        ),
        new SideShape(
            SideEnd.Round,
            BeltSizes.RoundReach
        ),
        new SideShape(
            SideEnd.Closed,
            BeltSizes.HalfRails
        ),
    });

    [Theory]
    [InlineData(0f, 0f, 1f)]
    [InlineData(0f, 0.5f, 1f)]
    [InlineData(0f, -0.5f, 0f)]
    [InlineData(0.5f, 0f, 0f)]
    [InlineData(-0.42f, 0f, 0.5f)]
    public void RisesFromTheOpenEdges(
        float right,
        float ahead,
        float share
    )
    {
        Assert.Equal(
            (BeltSizes.Surface + 0.1f) * share,
            StandingHeight.At(
                Shape,
                0.1f,
                right,
                ahead
            ),
            4
        );
    }
}
