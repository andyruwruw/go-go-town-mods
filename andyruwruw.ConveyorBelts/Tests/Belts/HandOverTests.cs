using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>Buildings get items at their wall, and no item is lost or doubled on the way there.</summary>
public sealed class HandOverTests : BeltTestBase
{
    [Theory]
    [InlineData(0.5f)]
    [InlineData(0.62f)]
    [InlineData(1f)]
    public void BuildingGetsTheItemAtItsWall(float wall)
    {
        List<string> target = Machines.Add(
            At(
                1,
                0
            ),
            5
        );
        Machines.Wall = wall;
        Belt belt = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Carry((0, 0, "Plank", 1));
        belt = Network.At(belt.Cell);

        for (int i = 0; i < 300 && target.Count == 0; i++)
        {
            Flow.Step(
                0.01f,
                0.01f,
                Machines
            );
            Assert.Equal(
                1,
                target.Count + BeltNetwork.CarriedBy(belt).Sum(item => item.Count)
            );
            Assert.True(target.Count == 1 || belt.Leaving == null || belt.Leaving.Travel <= wall);
        }

        Assert.Equal(
            new[] { "Plank" },
            target
        );
        Assert.InRange(
            belt.Leaving.Travel,
            wall,
            wall + 0.011f
        );
        Assert.False(belt.Leaving.IsInBuilding);
        Flow.Step(
            0f,
            0f,
            Machines
        );
        Assert.True(belt.Leaving == null || belt.Leaving.IsInBuilding);
    }

    [Fact]
    public void ItemWaitsOnThePieceUntilTheWallIsKnown()
    {
        List<string> target = Machines.Add(
            At(
                1,
                0
            ),
            5
        );
        Machines.IsWallUnknown = true;
        Belt belt = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Carry((0, 0, "Plank", 1));
        belt = Network.At(belt.Cell);
        for (int i = 0; i < 30; i++)
        {
            Run(Frame);
            Assert.Null(belt.Leaving);
        }

        Machines.IsWallUnknown = false;
        Run(2f);
        Assert.Equal(
            new[] { "Plank" },
            target
        );
    }

    [Fact]
    public void ItemWaitsAtTheWallWhenTheBuildingHasFilledUp()
    {
        List<string> target = Machines.Add(
            At(
                1,
                0
            ),
            1
        );
        Machines.Wall = 0.6f;
        Belt belt = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Carry((0, 0, "Plank", 1));
        belt = Network.At(belt.Cell);
        while (belt.Leaving == null)
        {
            Flow.Step(
                0.1f,
                0.1f,
                Machines
            );
        }

        target.Add("Stone");
        Run(5f);
        Assert.Equal(
            new[] { "Stone" },
            target
        );
        Assert.True(belt.Leaving.IsUndelivered);
        Assert.Equal(
            0.6f,
            belt.Leaving.Travel,
            3
        );

        target.Clear();
        Run(2f);
        Assert.Equal(
            new[] { "Plank" },
            target
        );
        Assert.Null(belt.Leaving);
    }

    [Fact]
    public void RestOfAStackWaitsAtTheWall()
    {
        List<string> target = Machines.Add(
            At(
                1,
                0
            ),
            4
        );
        Machines.Wall = 0.6f;
        Belt belt = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Carry((0, 0, "Plank", 4));
        belt = Network.At(belt.Cell);
        while (belt.Leaving == null)
        {
            Flow.Step(
                0.1f,
                0.1f,
                Machines
            );
        }

        target.AddRange(new[] { "Stone", "Stone", "Stone" });
        Run(3f);

        Assert.Equal(
            1,
            target.Count(item => item == "Plank")
        );
        Assert.Equal(
            3,
            belt.Leaving.Count
        );
    }

    [Fact]
    public void ItemComesBackWhenABeltStandsWhereTheBuildingWas()
    {
        Machines.Add(
            At(
                1,
                0
            ),
            5
        );
        Machines.Wall = 0.6f;
        Belt belt = SendOff();

        Place(
            1,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Run(3f);

        Assert.Null(belt.Leaving);
        Assert.Null(belt.Item);
        Assert.Equal(
            "Plank",
            Carried(
                1,
                0
            )
        );
    }

    [Fact]
    public void ItemComesBackWhenThePieceIsTurned()
    {
        List<string> target = Machines.Add(
            At(
                1,
                0
            ),
            5
        );
        Machines.Wall = 0.6f;
        Belt belt = SendOff();

        Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.North
        );
        Run(3f);

        Assert.Empty(target);
        Assert.Equal(
            "Plank",
            Carried(
                0,
                0
            )
        );
        Assert.Null(belt.Leaving);
    }

    [Fact]
    public void ItemOnItsWayIsSavedAndLoaded()
    {
        List<string> target = Machines.Add(
            At(
                1,
                0
            ),
            5
        );
        Machines.Wall = 0.6f;
        Belt belt = SendOff();
        Dictionary<int, BeltState> states = Network.Save();
        Assert.Equal(
            "Plank",
            states[belt.Id].Leaving
        );

        Reload(states);
        Run(3f);

        Assert.Equal(
            new[] { "Plank" },
            target
        );
    }

    [Fact]
    public void DeliveredItemIsNotSaved()
    {
        List<string> target = Machines.Add(
            At(
                1,
                0
            ),
            5
        );
        Belt belt = SendOff();

        Assert.Single(target);
        Assert.NotNull(belt.Leaving);
        Assert.Empty(Network.Save());
    }

    [Fact]
    public void TakeItemReturnsEveryItemOnce()
    {
        Machines.Add(
            At(
                1,
                0
            ),
            5
        );
        Machines.Wall = 0.6f;
        Belt belt = SendOff();
        belt.Item = new BeltItem(
            "Stone",
            2,
            Direction.East,
            0.2f
        );

        Assert.Equal(
            "Stone",
            Network.TakeItem(belt).Name
        );
        Assert.Equal(
            "Plank",
            Network.TakeItem(belt).Name
        );
        Assert.Null(Network.TakeItem(belt));
    }

    /// <summary>Puts a plank on a conveyor, and lets it start on the way to the building in front.</summary>
    private Belt SendOff()
    {
        Belt belt = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Carry((0, 0, "Plank", 1));
        belt = Network.At(belt.Cell);
        while (belt.Leaving == null)
        {
            Flow.Step(
                0.1f,
                0.1f,
                Machines
            );
        }

        return belt;
    }
}
