using System.Collections.Generic;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>A round robin takes one item from each belt in turn, and waits for the belt whose turn it is.</summary>
public sealed class RoundRobinTests : BeltTestBase
{
    [Fact]
    public void TakesFromEveryBeltInTurn()
    {
        List<string> target = AddRobin();
        Feed(
            At(
                1,
                -1
            ),
            Direction.North,
            "S",
            "S",
            "S"
        );
        Feed(
            At(
                0,
                0
            ),
            Direction.East,
            "W",
            "W",
            "W"
        );
        Feed(
            At(
                1,
                1
            ),
            Direction.South,
            "N",
            "N",
            "N"
        );

        Run(40f);

        Assert.Equal(
            "SWNSWNSWN",
            string.Concat(target)
        );
    }

    [Fact]
    public void WaitsForAnEmptyBeltWhoseTurnItIs()
    {
        List<string> target = AddRobin();
        Feed(
            At(
                1,
                -1
            ),
            Direction.North,
            "S",
            "S",
            "S"
        );
        Belt west = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );

        Run(20f);
        Assert.Equal(
            "S",
            string.Concat(target)
        );
        Assert.Equal(
            Direction.West,
            Network.NextFeeder(Network.At(At(
                1,
                0
            )))
        );

        BeltNetwork.Place(
            west,
            "W"
        );
        Run(20f);
        Assert.Equal(
            "SWS",
            string.Concat(target)
        );
    }

    [Fact]
    public void SkipsSidesWithoutABelt()
    {
        List<string> target = AddRobin();
        Feed(
            At(
                0,
                0
            ),
            Direction.East,
            "W",
            "W",
            "W"
        );
        Place(
            1,
            1,
            BeltKind.Conveyor,
            Direction.East
        );

        Run(30f);

        Assert.Equal(
            "WWW",
            string.Concat(target)
        );
    }

    [Fact]
    public void KeepsTheTurnWhenTheBeltInFrontIsFull()
    {
        Place(
            1,
            0,
            BeltKind.RoundRobin,
            Direction.East
        );
        Feed(
            At(
                1,
                -1
            ),
            Direction.North,
            "S",
            "S"
        );
        Feed(
            At(
                0,
                0
            ),
            Direction.East,
            "W",
            "W"
        );
        Run(20f);
        Assert.Equal(
            "S",
            Carried(
                1,
                0
            )
        );

        List<string> target = Machines.Add(
            At(
                2,
                0
            ),
            20
        );
        Run(30f);

        Assert.Equal(
            "SWSW",
            string.Concat(target)
        );
    }

    [Fact]
    public void RemembersTheTurnInTheSave()
    {
        List<string> target = AddRobin();
        Feed(
            At(
                1,
                -1
            ),
            Direction.North,
            "S"
        );
        Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Run(20f);
        Assert.Single(target);

        Reload(Network.Save());

        Assert.Equal(
            Direction.West,
            Network.NextFeeder(Network.At(At(
                1,
                0
            )))
        );
    }

    [Fact]
    public void HasNoTurnWithoutABelt()
    {
        AddRobin();

        Assert.Null(Network.NextFeeder(Network.At(At(
            1,
            0
        ))));
    }

    /// <summary>Adds a round robin that points east, with a building behind the belt in front of it.</summary>
    private List<string> AddRobin()
    {
        Place(
            1,
            0,
            BeltKind.RoundRobin,
            Direction.East
        );
        Place(
            2,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        return Machines.Add(
            At(
                3,
                0
            ),
            50
        );
    }

    /// <summary>Adds a grabber in a cell, with a building full of items behind it.</summary>
    private void Feed(
        Cell cell,
        Direction facing,
        params string[] items
    )
    {
        Machines.Add(
            cell.Step(facing.Opposite()),
            items.Length,
            items
        );
        Place(
            cell.X,
            cell.Y,
            BeltKind.Grabber,
            facing
        );
    }
}
