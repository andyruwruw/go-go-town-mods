using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

public class RunHeightsTests : BeltTestBase
{
    [Fact]
    public void ARowIsAsHighAsItsHighestFloor()
    {
        Belt dirt = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Belt grass = Place(
            1,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Belt path = Place(
            2,
            0,
            BeltKind.Conveyor,
            Direction.East
        );

        Dictionary<Belt, float> lifts = Lifts(new Dictionary<Belt, float>
        {
            [dirt] = -0.1f,
            [grass] = 0.005f,
            [path] = 0.1f,
        });

        Assert.Equal(
            0.2f,
            lifts[dirt],
            4
        );
        Assert.Equal(
            0.095f,
            lifts[grass],
            4
        );
        Assert.Equal(
            0f,
            lifts[path],
            4
        );
    }

    [Fact]
    public void PiecesThatAreNotConnectedKeepTheirOwnHeight()
    {
        Belt low = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.North
        );
        Belt high = Place(
            1,
            0,
            BeltKind.Conveyor,
            Direction.North
        );

        Dictionary<Belt, float> lifts = Lifts(new Dictionary<Belt, float>
        {
            [low] = -0.1f,
            [high] = 0.1f,
        });

        Assert.All(
            lifts.Values,
            lift => Assert.Equal(
                0f,
                lift
            )
        );
    }

    [Fact]
    public void ABeltFromTheSideIsPartOfTheRow()
    {
        Belt row = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Belt side = Place(
            0,
            -1,
            BeltKind.Conveyor,
            Direction.North
        );

        Assert.Equal(
            0.2f,
            Lifts(new Dictionary<Belt, float>
            {
                [row] = 0.1f,
                [side] = -0.1f,
            })[side],
            4
        );
    }

    [Fact]
    public void SkipsNeighboursWithoutAPlace()
    {
        Belt known = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Place(
            1,
            0,
            BeltKind.Conveyor,
            Direction.East
        );

        Assert.Equal(
            known,
            Assert.Single(Lifts(new Dictionary<Belt, float> { [known] = 0f })).Key
        );
    }

    private Dictionary<Belt, float> Lifts(Dictionary<Belt, float> floors)
    {
        return RunHeights.Lifts(
            Network,
            floors.Keys.ToDictionary(
                belt => belt,
                belt => PieceShaper.Of(
                    Network,
                    belt,
                    _ => null
                )
            ),
            belt => floors[belt]
        );
    }
}
