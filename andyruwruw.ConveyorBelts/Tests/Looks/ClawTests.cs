using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>The claw of a splitter takes items off the stack one after another, without jumps.</summary>
public sealed class ClawTests : BeltTestBase
{
    /// <summary>The height of an item.</summary>
    private const float Thickness = 0.2f;

    /// <summary>How far an item reaches from its middle.</summary>
    private const float Radius = 0.14f;

    /// <summary>Everything a splitter can lead to, and null for a building.</summary>
    public static IEnumerable<object[]> Nexts => All<BeltKind>().Select(kind => (BeltKind?)kind).Append(null).Select(kind => new object[] { kind });

    /// <summary>Describes a stack on the splitter, or items on their way out of it.</summary>
    private static ClawLoad Load(
        float along,
        float height,
        int count = 1
    )
    {
        return new ClawLoad
        {
            Along = along,
            Top = height + (count * Thickness),
            Thickness = Thickness,
            Radius = Radius,
        };
    }

    /// <summary>Returns the height of the tips of the fingers.</summary>
    private static float TipsOf(ClawArm arm)
    {
        return arm.Claw.Height - (ClawArm.Finger * MathF.Cos(arm.FingerDegrees * MathF.PI / 180f));
    }

    [Theory]
    [MemberData(nameof(Nexts))]
    public void ItemsLeaveTheTopOfAStackWithoutJumps(BeltKind? next)
    {
        const float Below = 0.6f;
        (float along, float height, _) = ItemPath.At(
            BeltKind.Splitter,
            next,
            0f,
            0f,
            Below
        );
        Assert.Equal(
            BeltSizes.Surface + Below,
            height,
            4
        );
        for (float travel = 0f; travel <= 1f; travel += 0.005f)
        {
            (float Along, float Height, float) now = ItemPath.At(
                BeltKind.Splitter,
                next,
                travel,
                0f,
                Below
            );
            Assert.InRange(
                now.Along - along,
                0f,
                0.03f
            );
            Assert.InRange(
                now.Height - height,
                -0.08f,
                0.04f
            );
            (along, height) = (now.Along, now.Height);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void ItemsAreCarriedOverTheStopper(int below)
    {
        for (float travel = 0f; travel <= 1f; travel += 0.005f)
        {
            (float along, float height, _) = ItemPath.At(
                BeltKind.Splitter,
                BeltKind.Conveyor,
                travel,
                0f,
                below * Thickness
            );
            if (along > 0.4f - Radius && along < 0.4f + Radius)
            {
                Assert.True(height > CraneParts.StopperTop);
            }
        }
    }

    [Theory]
    [InlineData(BeltKind.Grabber)]
    [InlineData(null)]
    public void ItemsAreSetDownBeforeAGate(BeltKind? next)
    {
        (float along, float height, _) = ItemPath.At(
            BeltKind.Splitter,
            next,
            ClawLift.LetsGoAt(true),
            0f,
            0.8f
        );

        Assert.True(along + Radius < BeltSizes.StraightReach);
        Assert.Equal(
            BeltSizes.Surface,
            height,
            3
        );
    }

    [Fact]
    public void TheClawTakesOneItemAfterAnother()
    {
        const float Step = 1f / 60f;
        const int Amount = 4;
        Belt splitter = Place(
            0,
            0,
            BeltKind.Splitter,
            Direction.East
        );
        for (int x = 1; x < 8; x++)
        {
            Place(
                x,
                0,
                BeltKind.Conveyor,
                Direction.East
            );
        }

        SetAmount(
            splitter,
            1
        );
        Carry((0, 0, "Log", Amount));
        splitter = Network.At(At(
            0,
            0
        ));
        var arm = new ClawArm();
        arm.Move(
            null,
            0f,
            Load(
                0f,
                BeltSizes.Surface,
                Amount
            ),
            Step
        );
        var carried = new HashSet<BeltItem>();
        for (int i = 0; i < 400; i++)
        {
            ClawPose before = arm.Claw;
            Flow.Step(
                Step,
                Step,
                Machines
            );
            BeltItem item = Network.LeavingFrom(splitter);
            float hold = ClawArm.HoldOn(
                item,
                BeltKind.Conveyor
            );
            ClawLoad? load = null;
            if (item != null)
            {
                (float along, float height, _) = ItemPath.At(
                    BeltKind.Splitter,
                    BeltKind.Conveyor,
                    item.Travel,
                    0f,
                    item.Below * Thickness
                );
                load = Load(
                    along,
                    height
                );
            }

            ClawLoad? stack = splitter.Item == null ? null : Load(
                0f,
                BeltSizes.Surface,
                splitter.Item.Count
            );
            arm.Move(
                load,
                hold,
                stack,
                Step
            );
            Assert.InRange(
                Vector2.Distance(
                    new Vector2(
                        before.Along,
                        before.Height
                    ),
                    new Vector2(
                        arm.Claw.Along,
                        arm.Claw.Height
                    )
                ),
                0f,
                0.12f
            );
            Assert.True(arm.ArmHeight >= arm.Claw.Height + ClawArm.ShortestRope);
            if (hold == 1f)
            {
                carried.Add(item);
                Assert.Equal(
                    load.Value.Along,
                    arm.Claw.Along,
                    4
                );
                Assert.InRange(
                    TipsOf(arm),
                    load.Value.Top - Thickness,
                    load.Value.Top
                );
            }

            if (hold == 0f && stack != null && MathF.Abs(arm.Claw.Along) < 0.3f)
            {
                Assert.True(TipsOf(arm) > stack.Value.Top - 0.02f);
            }
        }

        Assert.Equal(
            Amount,
            carried.Count
        );
        Assert.Equal(
            0f,
            arm.Claw.Along,
            3
        );
    }

    [Fact]
    public void TheClawStartsAboveTheStack()
    {
        ClawLoad stack = Load(
            0f,
            BeltSizes.Surface,
            5
        );
        var arm = new ClawArm();
        arm.Move(
            null,
            0f,
            stack,
            0.02f
        );

        Assert.True(TipsOf(arm) > stack.Top);
        Assert.True(arm.ArmHeight >= arm.Claw.Height + ClawArm.ShortestRope);

        arm.Rest();
        Assert.Equal(
            ClawArm.LowestArm,
            arm.ArmHeight
        );
    }

    [Fact]
    public void ItemsKnowHowManyWereBelowThem()
    {
        Belt first = Place(
            0,
            0,
            BeltKind.Splitter,
            Direction.East
        );
        Belt second = Place(
            1,
            0,
            BeltKind.Splitter,
            Direction.East
        );
        SetAmount(
            first,
            2
        );
        SetAmount(
            second,
            2
        );
        Place(
            2,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Carry((0, 0, "Log", 5));

        Run(0.5f);
        Assert.Equal(
            3,
            Network.LeavingFrom(Network.At(At(
                0,
                0
            ))).Below
        );

        Run(1f);
        Assert.Equal(
            0,
            Network.LeavingFrom(Network.At(At(
                1,
                0
            ))).Below
        );
    }

    [Fact]
    public void TheClawOpensAsFarAsTheItemIsWide()
    {
        ItemShape box = ItemShape.Box(
            new Vector3(
                -0.15f,
                0f,
                -0.15f
            ),
            new Vector3(
                0.15f,
                0.2f,
                0.15f
            )
        );

        Assert.InRange(
            box.GripRadius,
            0.13f,
            0.18f
        );
    }
}
