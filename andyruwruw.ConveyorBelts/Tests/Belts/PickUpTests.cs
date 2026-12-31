using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>Players take items off the belts one at a time.</summary>
public sealed class PickUpTests : BeltTestBase
{
    [Fact]
    public void OneItemOfAStackIsTaken()
    {
        Belt belt = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Carry((0, 0, "Plank", 2));
        belt = Network.At(belt.Cell);

        Assert.True(Network.TakeOne(
            belt,
            belt.Item
        ));
        Assert.Equal(
            "Plank",
            Carried(
                0,
                0
            )
        );
        Assert.True(Network.TakeOne(
            belt,
            belt.Item
        ));
        Assert.Null(belt.Item);
    }

    [Fact]
    public void ItemThatIsGoneCannotBeTaken()
    {
        Belt belt = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Carry((0, 0, "Plank", 1));
        belt = Network.At(belt.Cell);
        BeltItem item = Network.TakeItem(belt);

        Assert.False(Network.TakeOne(
            belt,
            item
        ));
        Assert.Equal(
            1,
            item.Count
        );
    }

    [Fact]
    public void OwnItemComesBeforeThoseOfTheNeighbours()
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
        Carry(
            (0, 0, "Plank", 1),
            (1, 0, "Stone", 1),
            (3, 0, "Coal", 1)
        );

        Assert.Equal(
            new[] { "Stone", "Plank" },
            Network.CarriedAround(Network.At(At(
                1,
                0
            ))).Select(carried => carried.Item.Name)
        );
        Assert.Equal(
            2,
            Network.CarriedAround(Network.At(At(
                2,
                0
            ))).Count()
        );
    }

    [Fact]
    public void ItemThatABuildingHasCannotBeTaken()
    {
        Machines.Add(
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
        while (belt.Leaving == null)
        {
            Flow.Step(
                0.1f,
                0.1f,
                Machines
            );
        }

        Assert.Empty(BeltNetwork.CarriedBy(belt));
        Assert.False(Network.TakeOne(
            belt,
            belt.Leaving
        ));
    }
}
