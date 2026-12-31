using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

public sealed class DirectionTests
{
    [Theory]
    [InlineData(Direction.North, 1, Direction.East)]
    [InlineData(Direction.West, 1, Direction.North)]
    [InlineData(Direction.North, -1, Direction.West)]
    [InlineData(Direction.South, 6, Direction.North)]
    [InlineData(Direction.East, -5, Direction.North)]
    public void TurnWrapsAround(
        Direction from,
        int turns,
        Direction expected
    )
    {
        Assert.Equal(
            expected,
            from.Turn(turns)
        );
    }

    [Theory]
    [InlineData(Direction.North)]
    [InlineData(Direction.East)]
    [InlineData(Direction.South)]
    [InlineData(Direction.West)]
    public void SteppingThereAndBackReturnsToTheCell(Direction direction)
    {
        Cell cell = new(
            1,
            5,
            5
        );

        Assert.NotEqual(
            cell,
            cell.Step(direction)
        );
        Assert.Equal(
            cell,
            cell.Step(direction).Step(direction.Opposite())
        );
    }

    [Theory]
    [InlineData(Direction.North, Direction.East, 3)]
    [InlineData(Direction.East, Direction.North, 1)]
    [InlineData(Direction.West, Direction.West, 0)]
    public void TurnsFromCountsClockwise(
        Direction to,
        Direction from,
        int expected
    )
    {
        Assert.Equal(
            expected,
            to.TurnsFrom(from)
        );
    }
}
