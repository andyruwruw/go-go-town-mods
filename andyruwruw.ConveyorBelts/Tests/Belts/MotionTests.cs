using System;
using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>What the player sees: items move at an even speed, without jumps, from building to building.</summary>
public sealed class MotionTests : BeltTestBase
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ItemKeepsAnEvenSpeedFromBuildingToBuildingAtAnyFrameRate(int seed)
    {
        const int pieces = 8;
        Machines.Add(
            At(
                0,
                0
            ),
            5,
            "Plank"
        );
        List<string> target = Machines.Add(
            At(
                pieces + 1,
                0
            ),
            5
        );
        Place(
            1,
            0,
            BeltKind.Grabber,
            Direction.East
        );
        for (int x = 2; x <= pieces; x++)
        {
            Place(
                x,
                0,
                BeltKind.Conveyor,
                Direction.East
            );
        }

        Flow.Step(
            0f,
            0f,
            Machines
        );
        Random random = new(seed);
        BeltItem item = Network.At(At(
            1,
            0
        )).Item;
        double distance = 0;
        while (distance < pieces + 0.9)
        {
            float cells = 0.001f + ((float)random.NextDouble() * 0.08f);
            distance += cells;
            Flow.Step(
                cells,
                cells,
                Machines
            );
            Assert.Equal(
                distance,
                PositionOf(item),
                3
            );
        }

        Assert.Equal(
            new[] { "Plank" },
            target
        );
        Run(1f);
        Assert.All(
            Network.Belts,
            belt => Assert.Null(belt.Leaving)
        );
    }

    [Fact]
    public void EachKindOfPieceHasItsOwnSpeed()
    {
        Dictionary<BeltKind, float> speeds = Enum.GetValues<BeltKind>().ToDictionary(
            kind => kind,
            _ => 1f
        );
        BeltFlow flow = new(
            Network,
            kind => speeds[kind]
        );
        speeds[BeltKind.Conveyor] = 2f;
        speeds[BeltKind.Splitter] = 0.5f;
        Machines.Add(
            At(
                0,
                0
            ),
            5,
            "Plank"
        );
        Belt grabber = Place(
            1,
            0,
            BeltKind.Grabber,
            Direction.East
        );
        Belt conveyor = Place(
            2,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Belt splitter = Place(
            3,
            0,
            BeltKind.Splitter,
            Direction.East
        );
        flow.Step(
            0f,
            0f,
            Machines
        );

        Assert.Equal(
            new[] { 4, 2, 8 },
            new[] { grabber, conveyor, splitter }.Select(StepsToCross)
        );

        int StepsToCross(Belt belt)
        {
            for (int steps = 0; ; steps++)
            {
                if (belt.Item == null || belt.Item.HasArrived)
                {
                    return steps;
                }

                flow.Step(
                    Frame,
                    Frame,
                    Machines
                );
                if (belt.Item == null)
                {
                    return steps + 1;
                }
            }
        }
    }

    [Fact]
    public void DeliveredItemIsInTheBuildingAtOnceButStillSlidesIn()
    {
        List<string> target = Machines.Add(
            At(
                1,
                0
            ),
            5
        );
        Belt belt = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Carry((0, 0, "Plank", 1));
        belt = Network.At(belt.Cell);
        BeltItem item = belt.Item;

        Flow.Step(
            0f,
            0f,
            Machines
        );

        Assert.Single(target);
        Assert.Null(belt.Item);
        Assert.Same(
            item,
            belt.Leaving
        );
        Assert.Empty(Network.Save());
        Flow.Step(
            0.5f,
            0.5f,
            Machines
        );
        Assert.Equal(
            0.5f,
            belt.Leaving.Travel
        );
        Flow.Step(
            0.5f,
            0.5f,
            Machines
        );
        Assert.Null(belt.Leaving);
        Assert.Single(target);
    }

    [Fact]
    public void SplitterFeedsABuildingOnePartPerCellOfTravel()
    {
        List<string> target = Machines.Add(
            At(
                1,
                0
            ),
            50
        );
        Place(
            0,
            0,
            BeltKind.Splitter,
            Direction.East
        );
        Carry((0, 0, "Plank", 4));

        List<int> delivered = new();
        for (int i = 0; i < 16; i++)
        {
            Flow.Step(
                Frame,
                Frame,
                Machines
            );
            delivered.Add(target.Count);
        }

        Assert.Equal(
            new[] { 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4 },
            delivered
        );
    }

    [Fact]
    public void StackMovesOnOnlyAfterTheLastItemIsOnIt()
    {
        Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Belt stacker = Place(
            1,
            0,
            BeltKind.Stacker,
            Direction.East
        );
        Belt next = Place(
            2,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        SetAmount(
            stacker,
            3
        );
        Carry(
            (0, 0, "Plank", 1),
            (1, 0, "Plank", 2)
        );
        (stacker, next) = (Network.At(stacker.Cell), Network.At(next.Cell));
        BeltItem last = Network.At(At(
            0,
            0
        )).Item;

        for (int i = 0; i < 4; i++)
        {
            Flow.Step(
                i == 0 ? 0f : Frame,
                Frame,
                Machines
            );
            Assert.Same(
                last,
                stacker.Joining
            );
            Assert.Equal(
                3,
                stacker.Item.Count
            );
            Assert.Null(next.Item);
        }

        Flow.Step(
            Frame,
            Frame,
            Machines
        );
        Assert.Null(stacker.Joining);
        Flow.Step(
            0f,
            0f,
            Machines
        );
        Assert.Equal(
            3,
            next.Item.Count
        );
    }

    [Fact]
    public void BlockedItemWaitsAtTheCentreAndStartsWithoutAJump()
    {
        Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Carry((0, 0, "Plank", 1));
        BeltItem item = Network.At(At(
            0,
            0
        )).Item;
        for (int i = 0; i < 20; i++)
        {
            Flow.Step(
                0.07f,
                0.07f,
                Machines
            );
            Assert.Equal(
                0.0,
                PositionOf(item),
                5
            );
        }

        Place(
            1,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Flow.Step(
            0.07f,
            0.07f,
            Machines
        );
        Assert.Equal(
            0.0,
            PositionOf(item),
            5
        );
        Flow.Step(
            0.07f,
            0.07f,
            Machines
        );
        Assert.Equal(
            0.07,
            PositionOf(item),
            5
        );
    }

    /// <summary>Where the item is drawn on a line that runs east, in cells.</summary>
    private double PositionOf(BeltItem item)
    {
        Belt belt = Network.Belts.Single(candidate => candidate.Item == item || candidate.Leaving == item);
        return belt.Leaving == item ? belt.Cell.X + item.Travel : belt.Cell.X - 1 + item.Travel;
    }
}
