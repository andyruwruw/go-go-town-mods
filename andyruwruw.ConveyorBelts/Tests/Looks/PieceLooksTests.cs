using System;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>Towns store IDs and the numbers of looks, so these lists may only grow at their end.</summary>
public sealed class PieceLooksTests
{
    [Fact]
    public void StoredNumbersKeepTheirMeaning()
    {
        Assert.Equal(
            Side.Left,
            PieceLooks.Exit(
                BeltKind.RotatingGrabber,
                0
            )
        );
        Assert.Equal(
            Side.Right,
            PieceLooks.Exit(
                BeltKind.RotatingGrabber,
                1
            )
        );
        Assert.True(PieceLooks.Count(BeltKind.Teleporter) >= 12);
    }

    [Fact]
    public void IdsKeepTheirNames()
    {
        Assert.Equal(
            new[] { "conveyor", "grabber", "rotating-grabber", "smart-grabber", "sorter", "round-robin", "stacker", "splitter", "teleporter" },
            new[]
            {
                BeltKind.Conveyor,
                BeltKind.Grabber,
                BeltKind.RotatingGrabber,
                BeltKind.SmartGrabber,
                BeltKind.Sorter,
                BeltKind.RoundRobin,
                BeltKind.Stacker,
                BeltKind.Splitter,
                BeltKind.Teleporter,
            }.Select(PieceIds.Of)
        );
        Assert.All(
            Enum.GetValues<BeltKind>(),
            kind => Assert.NotEmpty(PieceIds.Of(kind))
        );
    }

    [Theory]
    [InlineData(BeltKind.Conveyor)]
    [InlineData(BeltKind.Grabber)]
    [InlineData(BeltKind.SmartGrabber)]
    [InlineData(BeltKind.Sorter)]
    [InlineData(BeltKind.RoundRobin)]
    [InlineData(BeltKind.Stacker)]
    [InlineData(BeltKind.Splitter)]
    public void PiecesWithoutAnExitOrColorHaveOneLook(BeltKind kind)
    {
        Assert.Equal(
            1,
            PieceLooks.Count(kind)
        );
        Assert.Equal(
            Side.Front,
            PieceLooks.Exit(
                kind,
                0
            )
        );
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(99)]
    public void UnknownLooksCountAsTheFirst(int look)
    {
        Assert.Equal(
            Side.Left,
            PieceLooks.Exit(
                BeltKind.RotatingGrabber,
                look
            )
        );
        Assert.Equal(
            0,
            PieceLooks.Clamp(
                BeltKind.Teleporter,
                look
            )
        );
    }
}
