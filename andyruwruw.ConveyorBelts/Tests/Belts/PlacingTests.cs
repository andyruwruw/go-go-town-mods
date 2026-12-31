using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>Players can put an item on every piece, also on top of another, and it goes in when it can.</summary>
public sealed class PlacingTests : BeltTestBase
{
    public static IEnumerable<object[]> Kinds => All<BeltKind>().Select(kind => new object[] { kind });

    [Fact]
    public void PutsOneItemInTheMiddle()
    {
        Belt belt = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );

        BeltItem item = BeltNetwork.Place(
            belt,
            "Log"
        );

        Assert.Same(
            belt.Item,
            item
        );
        Assert.Equal(
            1,
            item.Count
        );
        Assert.Equal(
            1f,
            item.Travel
        );
        Assert.Equal(
            Direction.East,
            item.Heading
        );
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void EveryPieceTakesOneItemOnTopOfAnother(BeltKind kind)
    {
        Place(
            0,
            0,
            kind,
            Direction.East
        );
        Carry((0, 0, "Log", 1));
        Belt belt = Network.At(At(
            0,
            0
        ));

        BeltItem top = BeltNetwork.Place(
            belt,
            "Rock"
        );

        Assert.Same(
            top,
            belt.OnTop
        );
        Assert.Equal(
            "Log",
            belt.Item.Name
        );
        Assert.False(BeltNetwork.CanPlace(belt));
        Assert.Null(BeltNetwork.Place(
            belt,
            "Plank"
        ));
        Assert.Equal(
            new[] { "Rock", "Log" },
            BeltNetwork.CarriedBy(belt).Select(item => item.Name)
        );
    }

    [Fact]
    public void ASmartGrabberTakesAnythingFromAPlayer()
    {
        Belt belt = Place(
            0,
            0,
            BeltKind.SmartGrabber,
            Direction.East
        );
        SetItem(
            Network,
            belt,
            Side.Front,
            "Log"
        );
        Place(
            1,
            0,
            BeltKind.Conveyor,
            Direction.East
        );

        BeltNetwork.Place(
            Network.At(belt.Cell),
            "Rock"
        );
        Run(3f);

        Assert.Equal(
            "Rock",
            Carried(
                1,
                0
            )
        );
    }

    [Fact]
    public void ThePlacedItemMovesOn()
    {
        Belt first = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Belt second = Place(
            1,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        BeltNetwork.Place(
            first,
            "Log"
        );

        Run(3f);

        Assert.Null(first.Item);
        Assert.Equal(
            "Log",
            second.Item?.Name
        );
    }

    [Fact]
    public void TheItemOnTopGoesBeforeAnyOther()
    {
        Machines.Add(
            At(
                -1,
                0
            ),
            20,
            "Log",
            "Log",
            "Log",
            "Log"
        );
        List<string> target = Machines.Add(
            At(
                2,
                0
            ),
            20
        );
        Belt grabber = Place(
            0,
            0,
            BeltKind.Grabber,
            Direction.East
        );
        Place(
            1,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        while (grabber.Item == null)
        {
            Run(Frame);
        }

        BeltNetwork.Place(
            grabber,
            "Rock"
        );
        Run(20f);

        Assert.Equal(
            new[] { "Log", "Rock", "Log", "Log", "Log" },
            target
        );
    }

    [Fact]
    public void AStackerAddsTheItemOnTopToItsStack()
    {
        Place(
            0,
            0,
            BeltKind.Stacker,
            Direction.East
        );
        Carry((0, 0, "Log", 2));
        Belt stacker = Network.At(At(
            0,
            0
        ));

        BeltNetwork.Place(
            stacker,
            "Log"
        );
        Run(2f);

        Assert.Null(stacker.OnTop);
        Assert.Equal(
            "3 Log",
            Carried(
                0,
                0
            )
        );
    }

    [Fact]
    public void ThePlayerPicksUpTheItemOnTopFirst()
    {
        Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Carry((0, 0, "Log", 1));
        Belt belt = Network.At(At(
            0,
            0
        ));
        BeltItem top = BeltNetwork.Place(
            belt,
            "Rock"
        );

        Assert.Same(
            top,
            Network.CarriedAround(belt).First().Item
        );
        Assert.True(Network.TakeOne(
            belt,
            top
        ));
        Assert.Null(belt.OnTop);
        Assert.Equal(
            "Log",
            Carried(
                0,
                0
            )
        );
    }

    [Fact]
    public void TheItemOnTopIsSaved()
    {
        Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Carry((0, 0, "Log", 1));
        BeltNetwork.Place(
            Network.At(At(
                0,
                0
            )),
            "Rock"
        );

        Reload(Network.Save());

        Assert.Equal(
            "Rock",
            Network.At(At(
                0,
                0
            )).OnTop.Name
        );
        Assert.Equal(
            "Log",
            Carried(
                0,
                0
            )
        );
    }
}
