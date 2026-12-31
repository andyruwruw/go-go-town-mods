using System;
using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>Pieces that point at each other jam: nothing swaps, slips through, bounces, or disappears.</summary>
public sealed class FacingTests : BeltTestBase
{
    public static IEnumerable<object[]> Pairs()
    {
        return from left in All<BeltKind>()
               from right in All<BeltKind>()
               select new object[] { left, right };
    }

    private static void RunRandomLayout(int seed)
    {
        const int size = 6;
        string[] names = { "A", "B", "C" };
        Random random = new(seed);
        BeltNetwork network = new();
        BeltFlow flow = new(
            network,
            kind => 0.25f + ((((int)kind * 7) + seed) % 11 * 0.25f)
        );
        FakeMachines machines = new();
        for (int i = 0; i < 8; i++)
        {
            string[] items = Enumerable.Range(
                0,
                12
            ).Select(_ => names[random.Next(names.Length)]).ToArray();
            machines.Add(
                At(
                    random.Next(size),
                    random.Next(size)
                ),
                random.Next(
                    0,
                    30
                ),
                items
            );
        }

        List<string> ground = new();
        Dictionary<string, int> before = Count(
            network,
            ground,
            machines
        );
        Dictionary<BeltItem, (Cell Now, Cell Previous)> trail = new();
        for (int step = 0; step < 400; step++)
        {
            if (step < 40 || step % 25 == 0)
            {
                ChangeSomething(
                    network,
                    ground,
                    random,
                    names,
                    At(
                        random.Next(size),
                        random.Next(size)
                    )
                );
            }

            float frame = (float)random.NextDouble() * 0.5f;
            flow.Step(
                frame,
                frame,
                machines
            );

            Assert.Equal(
                before,
                Count(
                    network,
                    ground,
                    machines
                )
            );
            foreach (Belt belt in network.Belts.Where(belt => belt.Item != null))
            {
                Assert.InRange(
                    belt.Item.Travel,
                    0f,
                    1f
                );
                Assert.True(belt.Item.Count > 0);
                if (!trail.TryGetValue(
                    belt.Item,
                    out (Cell Now, Cell Previous) seen
                ))
                {
                    trail[belt.Item] = (belt.Cell, belt.Cell);
                }
                else if (seen.Now != belt.Cell)
                {
                    // An item can leave the other teleporter within the same step.
                    bool isStep = !belt.Item.Teleported && seen.Now.Step(belt.Item.Heading) == belt.Cell;
                    Assert.True(
                        !isStep || belt.Cell != seen.Previous || step % 25 == 0 || step < 45,
                        $"Seed {seed}, step {step}: {belt.Item.Name} went back to {belt.Cell}."
                    );
                    trail[belt.Item] = (belt.Cell, isStep ? seen.Now : belt.Cell);
                }
            }
        }
    }

    private static void ChangeSomething(
        BeltNetwork network,
        List<string> ground,
        Random random,
        string[] names,
        Cell cell
    )
    {
        Belt belt = network.At(cell);
        if (belt != null && ground.Count > 0 && BeltNetwork.Place(
            belt,
            ground[0]
        ) != null)
        {
            ground.RemoveAt(0);
            return;
        }

        if (belt == null || random.Next(4) == 0)
        {
            while (belt != null && network.TakeItem(belt) is BeltItem item)
            {
                ground.AddRange(Repeat(
                    item.Name,
                    item.Count
                ));
            }

            belt = Place(
                network,
                cell,
                (BeltKind)random.Next(All<BeltKind>().Length),
                (Direction)random.Next(DirectionMath.Count)
            );
        }

        Side side = All<Side>()[random.Next(3)];
        switch (belt.Kind)
        {
            case BeltKind.SmartGrabber:
                SetItem(
                    network,
                    belt,
                    Side.Front,
                    random.Next(2) == 0 ? null : names[random.Next(names.Length)]
                );
                break;
            case BeltKind.Sorter:
                SetItem(
                    network,
                    belt,
                    side,
                    random.Next(2) == 0 ? null : names[random.Next(names.Length)]
                );
                break;
            case BeltKind.Stacker or BeltKind.Splitter:
                SetUp(
                    network,
                    belt,
                    new PieceSetup
                    {
                        Amount = StackSizes.For(belt.Kind)[random.Next(4)],
                    }
                );
                break;
            default:
                SetLook(
                    network,
                    belt,
                    random.Next(Math.Min(
                        3,
                        PieceLooks.Count(belt.Kind)
                    ))
                );
                break;
        }
    }

    private static Dictionary<string, int> Count(
        BeltNetwork network,
        List<string> ground,
        FakeMachines machines
    )
    {
        return machines.AllItems
            .Concat(ground)
            .Concat(network.Belts.SelectMany(BeltNetwork.CarriedBy).SelectMany(item => Repeat(
                item.Name,
                item.Count
            )))
            .GroupBy(name => name)
            .OrderBy(group => group.Key)
            .ToDictionary(
                group => group.Key,
                group => group.Count()
            );
    }

    [Theory]
    [MemberData(nameof(Pairs))]
    public void FacingPiecesKeepTheirItems(
        BeltKind left,
        BeltKind right
    )
    {
        Place(
            0,
            0,
            left,
            Direction.East
        );
        Place(
            1,
            0,
            right,
            Direction.West
        );
        Unlink();
        Carry(
            (0, 0, "Plank", 1),
            (1, 0, "Stone", 1)
        );

        for (int i = 0; i < 40; i++)
        {
            Flow.Step(
                Frame,
                Frame,
                Machines
            );
            Assert.Equal(
                "Plank",
                Carried(
                    0,
                    0
                )
            );
            Assert.Equal(
                "Stone",
                Carried(
                    1,
                    0
                )
            );
        }
    }

    [Theory]
    [MemberData(nameof(Pairs))]
    public void NothingEntersAnEmptyPieceThroughItsFront(
        BeltKind left,
        BeltKind right
    )
    {
        Place(
            0,
            0,
            left,
            Direction.East
        );
        Place(
            1,
            0,
            right,
            Direction.West
        );
        Unlink();
        Carry((0, 0, "Plank", 1));

        Run(10f);

        Assert.Equal(
            "Plank",
            Carried(
                0,
                0
            )
        );
        Assert.Equal(
            "-",
            Carried(
                1,
                0
            )
        );
    }

    [Theory]
    [InlineData(BeltKind.Grabber)]
    [InlineData(BeltKind.RotatingGrabber)]
    [InlineData(BeltKind.SmartGrabber)]
    public void GrabbersStandingBackToBackKeepTheirItems(BeltKind right)
    {
        Place(
            0,
            0,
            BeltKind.Grabber,
            Direction.West
        );
        Place(
            1,
            0,
            right,
            Direction.East
        );
        Carry((0, 0, "Plank", 1));

        Run(10f);

        Assert.Equal(
            "Plank",
            Carried(
                0,
                0
            )
        );
        Assert.Equal(
            "-",
            Carried(
                1,
                0
            )
        );
    }

    [Theory]
    [InlineData(Side.Left)]
    [InlineData(Side.Right)]
    public void RotatingGrabberAndBeltPointingAtEachOtherJam(Side exit)
    {
        int y = exit == Side.Left ? 1 : -1;
        Belt grabber = Place(
            0,
            0,
            BeltKind.RotatingGrabber,
            Direction.East
        );
        SetExit(
            grabber,
            exit
        );
        Place(
            0,
            y,
            BeltKind.Conveyor,
            exit == Side.Left ? Direction.South : Direction.North
        );
        Carry(
            (0, 0, "Plank", 1),
            (0, y, "Stone", 1)
        );

        Run(10f);

        Assert.Equal(
            "Plank",
            Carried(
                0,
                0
            )
        );
        Assert.Equal(
            "Stone",
            Carried(
                0,
                y
            )
        );
    }

    [Fact]
    public void JamBacksUpAndClearsWhenOneBeltIsTurned()
    {
        List<string> left = Machines.Add(
            At(
                -3,
                0
            ),
            10,
            "A",
            "A",
            "A",
            "A"
        );
        List<string> right = Machines.Add(
            At(
                4,
                0
            ),
            10,
            "B",
            "B",
            "B",
            "B"
        );
        List<string> target = Machines.Add(
            At(
                1,
                1
            ),
            20
        );
        Place(
            -2,
            0,
            BeltKind.Grabber,
            Direction.East
        );
        Place(
            -1,
            0,
            BeltKind.Conveyor,
            Direction.East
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
            Direction.West
        );
        Place(
            2,
            0,
            BeltKind.Conveyor,
            Direction.West
        );
        Place(
            3,
            0,
            BeltKind.Grabber,
            Direction.West
        );

        Run(20f);
        Assert.Equal(
            "AAABBB",
            string.Concat(Enumerable.Range(
                -2,
                6
            ).Select(x => Carried(
                x,
                0
            )))
        );
        Assert.Single(left);
        Assert.Single(right);

        Place(
            1,
            0,
            BeltKind.Conveyor,
            Direction.North
        );
        Run(30f);
        Assert.Equal(
            4,
            target.Count(item => item == "A")
        );
        Assert.Equal(
            4,
            target.Count(item => item == "B")
        );
    }

    /// <summary>
    /// Random layouts of every piece, with settings, machines, and changes while running. Items must never be lost,
    /// copied, or stepped straight back to the cell they came from.
    /// </summary>
    [Fact]
    public void RandomLayoutsNeverLoseCopyOrBounceItems()
    {
        for (int seed = 0; seed < 400; seed++)
        {
            RunRandomLayout(seed);
        }
    }

    private void Unlink()
    {
        foreach (Belt belt in Network.Belts.Where(belt => belt.Partner != null).Take(1).ToList())
        {
            SetLook(
                Network,
                belt,
                1
            );
        }
    }
}
