using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>Conveyors and the three grabbers.</summary>
public sealed class BeltFlowTests : BeltTestBase
{
    [Fact]
    public void GrabberCarriesEverythingFromOneMachineToTheNext()
    {
        List<string> source = Machines.Add(
            At(
                0,
                0
            ),
            10,
            "Plank",
            "Plank",
            "Plank"
        );
        List<string> target = Machines.Add(
            At(
                4,
                0
            ),
            10
        );
        Place(
            1,
            0,
            BeltKind.Grabber,
            Direction.East
        );
        Place(
            2,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Place(
            3,
            0,
            BeltKind.Conveyor,
            Direction.East
        );

        Run(10f);

        Assert.Empty(source);
        Assert.Equal(
            new[] { "Plank", "Plank", "Plank" },
            target
        );
        Assert.All(
            Network.Belts,
            belt => Assert.Null(belt.Item)
        );
    }

    [Fact]
    public void ConveyorDoesNotTakeFromTheMachineBehindIt()
    {
        List<string> source = Machines.Add(
            At(
                0,
                0
            ),
            10,
            "Plank"
        );
        List<string> target = Machines.Add(
            At(
                2,
                0
            ),
            10
        );
        Place(
            1,
            0,
            BeltKind.Conveyor,
            Direction.East
        );

        Run(5f);

        Assert.Single(source);
        Assert.Empty(target);
    }

    [Fact]
    public void ItemTakesOneCellOfTravelPerPiece()
    {
        Machines.Add(
            At(
                0,
                0
            ),
            10,
            "Plank"
        );
        Belt grabber = Place(
            1,
            0,
            BeltKind.Grabber,
            Direction.East
        );
        Belt next = Place(
            2,
            0,
            BeltKind.Conveyor,
            Direction.East
        );

        Flow.Step(
            0f,
            0f,
            Machines
        );
        BeltItem item = grabber.Item;
        Assert.Equal(
            0f,
            item.Travel
        );

        Flow.Step(
            0.5f,
            0.5f,
            Machines
        );
        Assert.Same(
            item,
            grabber.Item
        );

        Flow.Step(
            0.5f,
            0.5f,
            Machines
        );
        Assert.Null(grabber.Item);
        Assert.Same(
            item,
            next.Item
        );
        Assert.Equal(
            0f,
            item.Travel
        );
        Assert.Equal(
            Direction.East,
            item.Heading
        );
    }

    [Fact]
    public void FullLineAdvancesTogether()
    {
        Machines.Add(
            At(
                0,
                0
            ),
            10,
            "A",
            "B",
            "C",
            "D"
        );
        List<string> target = Machines.Add(
            At(
                4,
                0
            ),
            0
        );
        Place(
            1,
            0,
            BeltKind.Grabber,
            Direction.East
        );
        Place(
            2,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Place(
            3,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Run(10f);
        Assert.Equal(
            "CBA",
            Carried(
                1,
                0
            ) + Carried(
                2,
                0
            ) + Carried(
                3,
                0
            )
        );
        Assert.Empty(target);

        target = Machines.Add(
            At(
                4,
                0
            ),
            1
        );
        Flow.Step(
            0f,
            BeltFlow.RetrySeconds,
            Machines
        );

        Assert.Equal(
            new[] { "A" },
            target
        );
        Assert.Equal(
            "DCB",
            Carried(
                1,
                0
            ) + Carried(
                2,
                0
            ) + Carried(
                3,
                0
            )
        );
    }

    [Fact]
    public void FullMachineIsOnlyAskedAtTheRetryInterval()
    {
        Machines.Add(
            At(
                1,
                0
            ),
            0
        );
        Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Carry((0, 0, "Plank", 1));

        for (int i = 0; i < 100; i++)
        {
            Flow.Step(
                0.01f,
                0.01f,
                Machines
            );
        }

        Assert.InRange(
            Machines.Calls,
            2,
            3
        );
    }

    [Fact]
    public void BlockedGrabberKeepsItsItemAndTakesNoMore()
    {
        List<string> source = Machines.Add(
            At(
                0,
                0
            ),
            10,
            "A",
            "B"
        );
        Place(
            1,
            0,
            BeltKind.Grabber,
            Direction.East
        );

        Run(10f);

        Assert.Equal(
            "A",
            Carried(
                1,
                0
            )
        );
        Assert.Equal(
            new[] { "B" },
            source
        );
    }

    [Fact]
    public void BeltsTurnCorners()
    {
        Machines.Add(
            At(
                0,
                0
            ),
            10,
            "Plank"
        );
        List<string> target = Machines.Add(
            At(
                2,
                2
            ),
            10
        );
        Place(
            1,
            0,
            BeltKind.Grabber,
            Direction.East
        );
        Place(
            2,
            0,
            BeltKind.Conveyor,
            Direction.North
        );
        Place(
            2,
            1,
            BeltKind.Conveyor,
            Direction.North
        );

        Run(10f);

        Assert.Equal(
            new[] { "Plank" },
            target
        );
    }

    [Fact]
    public void MergingBeltsTakeTurns()
    {
        Machines.Add(
            At(
                0,
                0
            ),
            50,
            Repeat(
                "A",
                10
            )
        );
        Machines.Add(
            At(
                4,
                0
            ),
            50,
            Repeat(
                "B",
                10
            )
        );
        List<string> target = Machines.Add(
            At(
                2,
                1
            ),
            6
        );
        Place(
            1,
            0,
            BeltKind.Grabber,
            Direction.East
        );
        Place(
            3,
            0,
            BeltKind.Grabber,
            Direction.West
        );
        Place(
            2,
            0,
            BeltKind.Conveyor,
            Direction.North
        );

        Run(30f);

        Assert.Equal(
            3,
            target.Count(item => item == "A")
        );
        Assert.Equal(
            3,
            target.Count(item => item == "B")
        );
    }

    [Theory]
    [InlineData(Side.Left, 1, 1)]
    [InlineData(Side.Right, 1, -1)]
    public void RotatingGrabberDeliversToItsExit(
        Side exit,
        int targetX,
        int targetY
    )
    {
        Machines.Add(
            At(
                0,
                0
            ),
            10,
            "Plank"
        );
        List<string> target = Machines.Add(
            At(
                targetX,
                targetY
            ),
            10
        );
        Belt grabber = Place(
            1,
            0,
            BeltKind.RotatingGrabber,
            Direction.East
        );
        SetExit(
            grabber,
            exit
        );

        Run(5f);

        Assert.Equal(
            new[] { "Plank" },
            target
        );
    }

    [Theory]
    [InlineData(BeltKind.Conveyor)]
    [InlineData(null)]
    public void RotatingGrabberNeverDeliversForward(BeltKind? front)
    {
        Machines.Add(
            At(
                0,
                0
            ),
            10,
            "Plank"
        );
        List<string> ahead = Machines.Add(
            At(
                front == null ? 2 : 3,
                0
            ),
            10
        );
        Belt grabber = Place(
            1,
            0,
            BeltKind.RotatingGrabber,
            Direction.East
        );
        if (front != null)
        {
            Place(
                2,
                0,
                front.Value,
                Direction.East
            );
        }

        Run(5f);
        SetLook(
            Network,
            grabber,
            2
        );
        Run(5f);

        Assert.Empty(ahead);
        Assert.Equal(
            "Plank",
            Carried(
                1,
                0
            )
        );
        Assert.Equal(
            Side.Left,
            grabber.Exit
        );
    }

    [Fact]
    public void PivotingARotatingGrabberSendsTheWaitingItemToTheOtherSide()
    {
        Machines.Add(
            At(
                0,
                0
            ),
            10,
            "Plank"
        );
        List<string> target = Machines.Add(
            At(
                1,
                -1
            ),
            10
        );
        Belt grabber = Place(
            1,
            0,
            BeltKind.RotatingGrabber,
            Direction.East
        );

        Run(5f);
        Assert.Equal(
            "Plank",
            Carried(
                1,
                0
            )
        );
        Assert.Empty(target);

        SetExit(
            grabber,
            Side.Right
        );
        Run(5f);
        Assert.Equal(
            new[] { "Plank" },
            target
        );
    }

    [Fact]
    public void SmartGrabberOnlyTakesItsItem()
    {
        List<string> source = Machines.Add(
            At(
                0,
                0
            ),
            10,
            "Stone",
            "Plank",
            "Stone",
            "Plank"
        );
        List<string> target = Machines.Add(
            At(
                2,
                0
            ),
            10
        );
        Belt smart = Place(
            1,
            0,
            BeltKind.SmartGrabber,
            Direction.East
        );
        SetItem(
            Network,
            smart,
            Side.Front,
            "Plank"
        );

        Run(10f);

        Assert.Equal(
            new[] { "Plank", "Plank" },
            target
        );
        Assert.Equal(
            new[] { "Stone", "Stone" },
            source
        );
    }

    [Fact]
    public void SmartGrabberWithNothingSetTakesAnyItemAndNeverSetsItself()
    {
        Machines.Add(
            At(
                0,
                0
            ),
            10,
            "Stone",
            "Plank",
            "Brick",
            "Stone"
        );
        List<string> target = Machines.Add(
            At(
                3,
                0
            ),
            10
        );
        Belt first = Place(
            1,
            0,
            BeltKind.SmartGrabber,
            Direction.East
        );
        Belt second = Place(
            2,
            0,
            BeltKind.SmartGrabber,
            Direction.East
        );

        for (int i = 0; i < 40; i++)
        {
            Flow.Step(
                Frame,
                Frame,
                Machines
            );
            Assert.Null(first.Filter());
            Assert.Null(second.Filter());
        }

        Assert.Equal(
            new[] { "Stone", "Plank", "Brick", "Stone" },
            target
        );
    }

    /// <summary>The order pieces were placed in must not decide whether the sorter or the belt gets the item.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SmartGrabberBesideABeltPicksItsItemOut(bool placeSmartFirst)
    {
        Machines.Add(
            At(
                0,
                0
            ),
            20,
            "Stone",
            "Plank",
            "Stone",
            "Plank",
            "Plank",
            "Stone"
        );
        List<string> end = Machines.Add(
            At(
                4,
                0
            ),
            20
        );
        List<string> picked = Machines.Add(
            At(
                2,
                2
            ),
            20
        );
        if (placeSmartFirst)
        {
            Place(
                2,
                1,
                BeltKind.SmartGrabber,
                Direction.North
            );
        }

        Place(
            3,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Place(
            1,
            0,
            BeltKind.Grabber,
            Direction.East
        );
        Place(
            2,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        if (!placeSmartFirst)
        {
            Place(
                2,
                1,
                BeltKind.SmartGrabber,
                Direction.North
            );
        }

        SetItem(
            Network,
            Network.At(At(
                2,
                1
            )),
            Side.Front,
            "Plank"
        );

        Run(30f);

        Assert.Equal(
            Repeat(
                "Plank",
                3
            ),
            picked
        );
        Assert.Equal(
            Repeat(
                "Stone",
                3
            ),
            end
        );
    }

    [Fact]
    public void LoopKeepsItemsMovingAndNeverLosesThem()
    {
        Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Place(
            1,
            0,
            BeltKind.Conveyor,
            Direction.North
        );
        Place(
            1,
            1,
            BeltKind.Conveyor,
            Direction.West
        );
        Place(
            0,
            1,
            BeltKind.Conveyor,
            Direction.South
        );
        Carry((0, 1, "Plank", 1));

        HashSet<Cell> visited = new();
        for (int i = 0; i < 40; i++)
        {
            Flow.Step(
                Frame,
                Frame,
                Machines
            );
            visited.Add(Assert.Single(
                Network.Belts,
                belt => belt.Item != null
            ).Cell);
        }

        Assert.Equal(
            4,
            visited.Count
        );
    }

    /// <summary>Recursion per piece would overflow the stack here and take the game down.</summary>
    [Fact]
    public void VeryLongLinesWork()
    {
        const int length = 50000;
        for (int x = 0; x < length; x++)
        {
            Place(
                x,
                0,
                BeltKind.Conveyor,
                Direction.East
            );
        }

        Carry((0, 0, "Plank", 1));
        Flow.Step(
            1f,
            1f,
            Machines
        );

        Assert.Equal(
            "Plank",
            Carried(
                1,
                0
            )
        );
    }
}
