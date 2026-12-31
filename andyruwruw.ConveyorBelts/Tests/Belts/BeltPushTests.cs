using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

public class BeltPushTests
{
    [Theory]
    [InlineData(Direction.North, 0f, 0.5f)]
    [InlineData(Direction.East, 0.5f, 0f)]
    [InlineData(Direction.South, 0f, -0.5f)]
    [InlineData(Direction.West, -0.5f, 0f)]
    public void MovesAlongTheBelt(
        Direction towards,
        float x,
        float y
    )
    {
        Assert.Equal(
            (x, y),
            BeltPush.Shift(
                towards,
                (0f, 0f),
                1f,
                4f,
                false,
                0.5f
            )
        );
    }

    [Theory]
    [InlineData(BeltKind.Conveyor, true)]
    [InlineData(BeltKind.Splitter, true)]
    [InlineData(BeltKind.Sorter, true)]
    [InlineData(BeltKind.RotatingGrabber, false)]
    [InlineData(BeltKind.RoundRobin, false)]
    [InlineData(BeltKind.Teleporter, false)]
    public void OnlyBeltsAndSortersMovePeople(
        BeltKind kind,
        bool isMoving
    )
    {
        Assert.Equal(
            isMoving,
            BeltPush.Moves(kind)
        );
    }

    [Fact]
    public void IsNeverFasterThanWalkingAgainstIt()
    {
        (float _, float y) = BeltPush.Shift(
            Direction.North,
            (0f, 0f),
            15f,
            2f,
            true,
            1f
        );

        Assert.InRange(
            y,
            0.1f,
            1.9f
        );
    }

    [Fact]
    public void PullsThoseWhoStandToTheMiddle()
    {
        (float x, float y) = BeltPush.Shift(
            Direction.North,
            (0.3f, -0.4f),
            1f,
            4f,
            false,
            0.1f
        );

        Assert.Equal(
            -0.1f,
            x,
            4
        );
        Assert.Equal(
            0.1f,
            y,
            4
        );
    }

    [Fact]
    public void DoesNotOvershootTheMiddle()
    {
        Assert.Equal(
            -0.02f,
            BeltPush.Shift(
                Direction.East,
                (0f, 0.02f),
                1f,
                4f,
                false,
                0.1f
            ).Y,
            4
        );
    }

    [Fact]
    public void LetsThoseWhoWalkLeaveSideways()
    {
        Assert.Equal(
            0f,
            BeltPush.Shift(
                Direction.North,
                (0.3f, 0f),
                1f,
                4f,
                true,
                0.1f
            ).X
        );
    }
}
