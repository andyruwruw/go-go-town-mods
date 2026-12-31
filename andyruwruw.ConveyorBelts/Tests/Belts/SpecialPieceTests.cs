using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>Sorters, stackers, splitters, and teleporters.</summary>
public sealed class SpecialPieceTests : BeltTestBase
{
    [Fact]
    public void SorterSendsEachItemToItsSideAndTheRestToTheOpenOne()
    {
        Machines.Add(
            At(
                0,
                0
            ),
            20,
            "Stone",
            "Plank",
            "Brick",
            "Clay",
            "Plank",
            "Stone"
        );
        (List<string> left, List<string> front, List<string> right) = AddSorter();
        Belt sorter = Network.At(At(
            2,
            0
        ));
        SetItem(
            Network,
            sorter,
            Side.Left,
            "Plank"
        );
        SetItem(
            Network,
            sorter,
            Side.Right,
            "Stone"
        );

        Run(30f);

        Assert.Equal(
            Repeat(
                "Plank",
                2
            ),
            left
        );
        Assert.Equal(
            new[] { "Brick", "Clay" },
            front
        );
        Assert.Equal(
            Repeat(
                "Stone",
                2
            ),
            right
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SorterWithNothingSetSharesEvenly(bool deliverByBelt)
    {
        Machines.Add(
            At(
                0,
                0
            ),
            20,
            Repeat(
                "Plank",
                9
            )
        );
        (List<string> left, List<string> front, List<string> right) = AddSorter();
        if (deliverByBelt)
        {
            front = Machines.Add(
                At(
                    4,
                    0
                ),
                20
            );
            Place(
                3,
                0,
                BeltKind.Conveyor,
                Direction.East
            );
        }

        Run(40f);

        Assert.Equal(
            new[] { 3, 3, 3 },
            new[] { left.Count, front.Count, right.Count }
        );
    }

    [Fact]
    public void SorterLeavesItemsItHasNoSideForOnTheBeltBefore()
    {
        Machines.Add(
            At(
                0,
                0
            ),
            20,
            "Brick"
        );
        AddSorter();
        foreach (Side side in All<Side>())
        {
            SetItem(
                Network,
                Network.At(At(
                    2,
                    0
                )),
                side,
                "Plank"
            );
        }

        Run(10f);

        Assert.Equal(
            "Brick",
            Carried(
                1,
                0
            )
        );
        Assert.Equal(
            "-",
            Carried(
                2,
                0
            )
        );
    }

    [Fact]
    public void SorterSkipsAFullSideWhenAnotherIsOpen()
    {
        Machines.Add(
            At(
                0,
                0
            ),
            20,
            Repeat(
                "Plank",
                6
            )
        );
        (List<string> left, List<string> front, List<string> right) = AddSorter(leftCapacity: 1);

        Run(40f);

        Assert.Single(left);
        Assert.Equal(
            5,
            front.Count + right.Count
        );
    }

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    public void StackerWaitsForAFullStack(int amount)
    {
        List<string> source = Machines.Add(
            At(
                0,
                0
            ),
            20,
            Repeat(
                "Plank",
                amount - 1
            )
        );
        List<string> target = Machines.Add(
            At(
                3,
                0
            ),
            20
        );
        Place(
            1,
            0,
            BeltKind.Grabber,
            Direction.East
        );
        Belt stacker = Place(
            2,
            0,
            BeltKind.Stacker,
            Direction.East
        );
        SetAmount(
            stacker,
            amount
        );

        Run(20f);
        Assert.Equal(
            amount - 1,
            stacker.Item.Count
        );
        Assert.Empty(target);

        source.Add("Plank");
        Run(5f);
        Assert.Null(stacker.Item);
        Assert.Equal(
            amount,
            target.Count
        );
    }

    [Fact]
    public void StackerSendsAPartialStackOnWhenAnotherItemIsNext()
    {
        Machines.Add(
            At(
                0,
                0
            ),
            20,
            "Plank",
            "Plank",
            "Stone"
        );
        List<string> target = Machines.Add(
            At(
                3,
                0
            ),
            20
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
            BeltKind.Stacker,
            Direction.East
        );

        Run(20f);

        Assert.Equal(
            new[] { "Plank", "Plank" },
            target
        );
        Assert.Equal(
            "Stone",
            Carried(
                2,
                0
            )
        );
    }

    [Fact]
    public void StackerTakesOnlyWhatFitsFromAnotherStack()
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
        SetAmount(
            stacker,
            5
        );
        Carry(
            (0, 0, "Plank", 4),
            (1, 0, "Plank", 3)
        );

        Run(5f);

        Assert.Equal(
            "2 Plank",
            Carried(
                0,
                0
            )
        );
        Assert.Equal(
            "5 Plank",
            Carried(
                1,
                0
            )
        );
    }

    [Fact]
    public void StackMovesAsOneAndAMachineTakesWhatFits()
    {
        List<string> target = Machines.Add(
            At(
                2,
                0
            ),
            3
        );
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
            Direction.East
        );
        Carry((0, 0, "Plank", 5));

        Run(5f);

        Assert.Equal(
            3,
            target.Count
        );
        Assert.Equal(
            "2 Plank",
            Carried(
                1,
                0
            )
        );
    }

    [Theory]
    [InlineData(1, new[] { 1, 1, 1, 1, 1 })]
    [InlineData(2, new[] { 2, 2, 1 })]
    [InlineData(8, new[] { 5 })]
    public void SplitterHandsOnPartsOfTheSetSize(
        int amount,
        int[] expected
    )
    {
        Place(
            0,
            0,
            BeltKind.Splitter,
            Direction.East
        );
        SetAmount(
            Network.At(At(
                0,
                0
            )),
            amount
        );
        for (int x = 1; x <= 5; x++)
        {
            Place(
                x,
                0,
                BeltKind.Conveyor,
                Direction.East
            );
        }

        Carry((0, 0, "Plank", 5));

        Run(20f);

        int[] parts = Network.Belts.Where(belt => belt.Item != null).OrderByDescending(belt => belt.Cell.X).Select(belt => belt.Item.Count).ToArray();
        Assert.Equal(
            expected,
            parts
        );
    }

    [Fact]
    public void TeleporterMovesItemsToTheOtherEndOnAnyLevel()
    {
        Machines.Add(
            At(
                0,
                0
            ),
            20,
            "Plank",
            "Stone",
            "Brick"
        );
        Cell far = new(
            7,
            40,
            40
        );
        List<string> target = Machines.Add(
            far.Step(Direction.North).Step(Direction.North),
            20
        );
        Place(
            Network,
            far.Step(Direction.North),
            BeltKind.Grabber,
            Direction.North
        );
        Place(
            1,
            0,
            BeltKind.Grabber,
            Direction.East
        );
        Belt entry = Place(
            2,
            0,
            BeltKind.Teleporter,
            Direction.East
        );
        Belt exit = Place(
            Network,
            far,
            BeltKind.Teleporter,
            Direction.North
        );

        Run(20f);

        Assert.Same(
            exit,
            entry.Partner
        );
        Assert.Equal(
            new[] { "Plank", "Stone", "Brick" },
            target
        );
    }

    [Fact]
    public void TeleportersWorkBothWaysAtOnce()
    {
        Machines.Add(
            At(
                0,
                0
            ),
            20,
            Repeat(
                "A",
                5
            )
        );
        Machines.Add(
            At(
                0,
                10
            ),
            20,
            Repeat(
                "B",
                5
            )
        );
        List<string> nearTarget = Machines.Add(
            At(
                2,
                2
            ),
            20
        );
        List<string> farTarget = Machines.Add(
            At(
                2,
                12
            ),
            20
        );
        Place(
            2,
            1,
            BeltKind.Grabber,
            Direction.North
        );
        Place(
            2,
            11,
            BeltKind.Grabber,
            Direction.North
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
            BeltKind.Teleporter,
            Direction.North
        );
        Place(
            1,
            10,
            BeltKind.Grabber,
            Direction.East
        );
        Place(
            2,
            10,
            BeltKind.Teleporter,
            Direction.North
        );

        Run(60f);

        Assert.Equal(
            Repeat(
                "B",
                5
            ),
            nearTarget
        );
        Assert.Equal(
            Repeat(
                "A",
                5
            ),
            farTarget
        );
    }

    [Theory]
    [InlineData(Direction.North)]
    [InlineData(Direction.East)]
    [InlineData(Direction.South)]
    [InlineData(Direction.West)]
    public void TeleportersHaveNoDirection(Direction side)
    {
        Place(
            0,
            0,
            BeltKind.Teleporter,
            Direction.East
        );
        Cell source = At(
            0,
            0
        ).Step(side);
        BeltNetwork.Place(
            Place(
                Network,
                source,
                BeltKind.Conveyor,
                side.Opposite()
            ),
            "Plank"
        );
        Belt exit = Place(
            10,
            0,
            BeltKind.Teleporter,
            Direction.East
        );
        for (int i = 0; i < DirectionMath.Count; i++)
        {
            Place(
                Network,
                exit.Cell.Step((Direction)i),
                BeltKind.Conveyor,
                (Direction)i
            );
        }

        Run(10f);
        Assert.Equal(
            "Plank",
            Carried(
                10,
                0
            )
        );

        Cell target = exit.Cell.Step(side);
        Belt grabber = Place(
            Network,
            target,
            BeltKind.Grabber,
            side
        );
        Run(3f);
        Assert.Equal(
            "Plank",
            grabber.Item?.Name
        );
        Assert.Null(exit.Item);
    }

    [Fact]
    public void GrabbersLeaveItemsThatStillHaveToGoToTheOtherEnd()
    {
        Belt near = Place(
            0,
            0,
            BeltKind.Teleporter,
            Direction.East
        );
        Belt far = Place(
            10,
            0,
            BeltKind.Teleporter,
            Direction.East
        );
        Belt grabber = Place(
            1,
            0,
            BeltKind.Grabber,
            Direction.East
        );
        BeltNetwork.Place(
            near,
            "First"
        );
        Run(3f);
        BeltNetwork.Place(
            near,
            "Second"
        );
        Run(10f);

        Assert.Equal(
            "First",
            far.Item?.Name
        );
        Assert.Equal(
            "Second",
            near.Item?.Name
        );
        Assert.Null(grabber.Item);

        Network.Remove(far.Id);
        Run(3f);
        Assert.Equal(
            "Second",
            grabber.Item?.Name
        );
    }

    [Fact]
    public void AnItemAPlayerPlacesIsAtTheOtherEndAtOnceUnlessThatIsTaken()
    {
        Belt near = Place(
            0,
            0,
            BeltKind.Teleporter,
            Direction.East
        );
        Belt far = Place(
            10,
            0,
            BeltKind.Teleporter,
            Direction.East
        );
        BeltNetwork.Place(
            near,
            "First"
        );
        Run(Frame);
        Assert.Null(near.Item);
        Assert.Equal(
            "First",
            far.Item?.Name
        );

        BeltNetwork.Place(
            near,
            "Second"
        );
        Run(10f);
        Assert.Equal(
            "Second",
            near.Item?.Name
        );
        Assert.Equal(
            "First",
            far.Item?.Name
        );

        Network.TakeItem(far);
        Run(Frame);
        Assert.Null(near.Item);
        Assert.Equal(
            "Second",
            far.Item?.Name
        );
    }

    [Fact]
    public void TeleporterWithoutAPartnerTakesNothing()
    {
        Machines.Add(
            At(
                0,
                0
            ),
            20,
            "Plank"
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
            BeltKind.Teleporter,
            Direction.East
        );

        Run(10f);

        Assert.Equal(
            "Plank",
            Carried(
                1,
                0
            )
        );
        Assert.Equal(
            "-",
            Carried(
                2,
                0
            )
        );
    }

    [Fact]
    public void TurningATeleporterKeepsItsPartnerAndDeletingItDoesNot()
    {
        Belt a = Place(
            0,
            0,
            BeltKind.Teleporter,
            Direction.East
        );
        Belt b = Place(
            2,
            0,
            BeltKind.Teleporter,
            Direction.East
        );

        Place(
            0,
            0,
            BeltKind.Teleporter,
            Direction.North
        );
        Assert.Same(
            b,
            a.Partner
        );

        Network.Remove(a.Id);
        Assert.Null(a.Partner);
        Assert.Null(b.Partner);
    }

    private (List<string> Left, List<string> Front, List<string> Right) AddSorter(int leftCapacity = 20)
    {
        Place(
            1,
            0,
            BeltKind.Grabber,
            Direction.East
        );
        Place(
            2,
            0,
            BeltKind.Sorter,
            Direction.East
        );
        return (Machines.Add(
            At(
                2,
                1
            ),
            leftCapacity
        ), Machines.Add(
            At(
                3,
                0
            ),
            20
        ), Machines.Add(
            At(
                2,
                -1
            ),
            20
        ));
    }
}
