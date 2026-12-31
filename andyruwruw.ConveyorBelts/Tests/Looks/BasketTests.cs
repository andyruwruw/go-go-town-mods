using System;
using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>The basket of a stacker tips its stack out, and items move without jumps on every way.</summary>
public sealed class BasketTests : BeltTestBase
{
    /// <summary>All pieces, and null for a building.</summary>
    private static readonly BeltKind?[] Ends = All<BeltKind>().Select(kind => (BeltKind?)kind).Append(null).ToArray();

    public static IEnumerable<object[]> Ways => from start in Ends
                                                from end in Ends
                                                where start != null || end != null
                                                select new object[] { start, end };

    [Theory]
    [MemberData(nameof(Ways))]
    public void ItemsMoveWithoutJumps(
        BeltKind? start,
        BeltKind? end
    )
    {
        const float pile = 0.2f;
        (float along, float height, float degrees) = ItemPath.At(
            start,
            end,
            0f,
            pile
        );
        Assert.Equal(
            0f,
            along,
            4
        );
        Assert.Equal(
            ItemPath.RestAt(start),
            height,
            4
        );
        Assert.Equal(
            0f,
            degrees,
            4
        );

        for (float travel = 0f; travel <= 1f; travel += 0.005f)
        {
            (float Along, float Height, float Degrees) next = ItemPath.At(
                start,
                end,
                travel,
                pile
            );
            Assert.InRange(
                next.Along - along,
                -0.02f,
                0.03f
            );
            Assert.InRange(
                next.Height - height,
                -0.04f,
                0.04f
            );
            Assert.InRange(
                next.Degrees - degrees,
                -4f,
                4f
            );
            (along, height, degrees) = next;
        }

        (along, height, degrees) = ItemPath.At(
            start,
            end,
            1f,
            pile
        );
        Assert.Equal(
            1f,
            along,
            4
        );
        Assert.Equal(
            ItemPath.RestAt(end) + pile,
            height,
            4
        );
        Assert.Equal(
            0f,
            degrees,
            4
        );
    }

    [Fact]
    public void ItemsHopOverTheRim()
    {
        float rim = BasketFlip.HeightAt(1f);
        for (float travel = 1f - BasketFlip.RadiusAt(1f) - 0.03f; travel < 1f - BasketFlip.RadiusAt(1f) + 0.03f; travel += 0.01f)
        {
            Assert.True(ItemPath.At(
                BeltKind.Conveyor,
                BeltKind.Stacker,
                travel
            ).Height > rim);
        }
    }

    [Fact]
    public void StacksStandUprightBeforeAGate()
    {
        float gate = BeltSizes.StraightReach - (BeltSizes.GateDepth / 2f);

        Assert.Equal(
            0f,
            ItemPath.At(
                BeltKind.Stacker,
                BeltKind.SmartGrabber,
                gate + 0.02f
            ).Degrees,
            3
        );
        Assert.Equal(
            0f,
            ItemPath.At(
                BeltKind.Stacker,
                null,
                gate + 0.02f
            ).Degrees,
            3
        );
    }

    [Fact]
    public void TheBasketTipsOnceForEachStack()
    {
        Belt stacker = Place(
            0,
            0,
            BeltKind.Stacker,
            Direction.East
        );
        Place(
            1,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        SetAmount(
            stacker,
            2
        );
        var swing = new BasketSwing();
        BeltNetwork.Place(
            stacker,
            "Log"
        );
        Assert.Equal(
            0f,
            Highest(
                swing,
                stacker
            )
        );

        BeltNetwork.Place(
            stacker,
            "Log"
        );
        Assert.InRange(
            Highest(
                swing,
                stacker
            ),
            100f,
            BasketFlip.MaxDegrees
        );
        Assert.Equal(
            0f,
            swing.Degrees
        );
        Assert.Equal(
            "2 Log",
            Carried(
                1,
                0
            )
        );
    }

    [Fact]
    public void TheBasketComesBackWhileAStackWaitsForABuilding()
    {
        Belt stacker = Place(
            0,
            0,
            BeltKind.Stacker,
            Direction.East
        );
        SetAmount(
            stacker,
            1
        );
        BeltNetwork.Place(
            stacker,
            "Log"
        );
        stacker.Item = null;
        stacker.Leaving = new BeltItem(
            "Log",
            1,
            Direction.East,
            0f
        );
        stacker.Leaving.DepartToBuilding(
            Direction.East,
            0.5f
        );
        var swing = new BasketSwing();
        float highest = 0f;
        for (int i = 0; i < 100; i++)
        {
            stacker.Leaving.Advance(0.02f);
            swing.Move(
                Network,
                stacker,
                0.02f
            );
            highest = Math.Max(
                highest,
                swing.Degrees
            );
        }

        Assert.InRange(
            highest,
            100f,
            BasketFlip.MaxDegrees
        );
        Assert.Equal(
            0f,
            swing.Degrees
        );

        stacker.Leaving.Deliver();
        stacker.Leaving.Advance(0.02f);
        swing.Move(
            Network,
            stacker,
            0.02f
        );
        Assert.Equal(
            0f,
            swing.Degrees
        );
    }

    /// <summary>Runs the town for a while and returns how far the basket was tipped at most.</summary>
    private float Highest(
        BasketSwing swing,
        Belt stacker
    )
    {
        float highest = 0f;
        for (float time = 0f; time < 4f; time += 0.02f)
        {
            Flow.Step(
                0.02f,
                0.02f,
                Machines
            );
            swing.Move(
                Network,
                stacker,
                0.02f
            );
            highest = Math.Max(
                highest,
                swing.Degrees
            );
        }

        return highest;
    }
}
