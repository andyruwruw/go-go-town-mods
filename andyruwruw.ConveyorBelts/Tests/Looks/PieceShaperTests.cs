using System;
using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>Pieces join their neighbours without gaps, loop under at open ends, and have gates at buildings.</summary>
public sealed class PieceShaperTests : BeltTestBase
{
    private const int Front = 0;
    private const int Right = 1;
    private const int Back = 2;
    private const int Left = 3;

    /// <summary>Returns true when a side is connected to the next piece.</summary>
    private static bool IsJoined(SideEnd end)
    {
        return end is SideEnd.Open or SideEnd.Straight or SideEnd.Joined or SideEnd.Hub;
    }

    [Fact]
    public void LoneConveyorLoopsUnderAtBothEnds()
    {
        PieceShape shape = PieceShaper.Alone(
            BeltKind.Conveyor,
            0
        );

        Assert.Equal(
            SideEnd.Round,
            shape[Front].End
        );
        Assert.Equal(
            SideEnd.Round,
            shape[Back].End
        );
        Assert.Equal(
            SideEnd.Closed,
            shape[Left].End
        );
        Assert.Equal(
            SideEnd.Closed,
            shape[Right].End
        );
    }

    [Fact]
    public void ConveyorsInALineRunOnIntoEachOther()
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

        Assert.Equal(
            SideEnd.Round,
            Shape(first)[Back].End
        );
        Assert.Equal(
            SideEnd.Straight,
            Shape(first)[Front].End
        );
        Assert.Equal(
            SideEnd.Straight,
            Shape(second)[Back].End
        );
        Assert.Equal(
            SideEnd.Round,
            Shape(second)[Front].End
        );
    }

    [Fact]
    public void ConveyorFromTheSideReachesTheOtherBelt()
    {
        Belt main = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.North
        );
        Place(
            0,
            -1,
            BeltKind.Conveyor,
            Direction.North
        );
        Belt side = Place(
            -1,
            0,
            BeltKind.Conveyor,
            Direction.East
        );

        Assert.Equal(
            new SideShape(
                SideEnd.Joined,
                BeltSizes.JoinedReach
            ),
            Shape(side)[Front]
        );
        Assert.Equal(
            SideEnd.Open,
            Shape(main)[Left].End
        );
        Assert.Equal(
            SideEnd.Closed,
            Shape(main)[Right].End
        );
        Assert.Equal(
            SideEnd.Straight,
            Shape(main)[Back].End
        );
        Assert.Equal(
            1f,
            BeltSizes.JoinedReach + BeltSizes.HalfBelt,
            5
        );
    }

    [Fact]
    public void CornerStartsRightBehindTheBeltThatFeedsIt()
    {
        Belt corner = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.North
        );
        Place(
            -1,
            0,
            BeltKind.Conveyor,
            Direction.East
        );

        Assert.Equal(
            new SideShape(
                SideEnd.Round,
                BeltSizes.CornerReach
            ),
            Shape(corner)[Back]
        );
    }

    [Fact]
    public void BeltsNextToEachOtherStayClosed()
    {
        Belt first = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.North
        );
        Belt second = Place(
            1,
            0,
            BeltKind.Conveyor,
            Direction.North
        );

        Assert.Equal(
            SideEnd.Closed,
            Shape(first)[Right].End
        );
        Assert.Equal(
            SideEnd.Closed,
            Shape(second)[Left].End
        );
    }

    [Fact]
    public void GrabberReachesTheBeltItTakesFrom()
    {
        Belt main = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.North
        );
        Belt grabber = Place(
            1,
            0,
            BeltKind.Grabber,
            Direction.East
        );

        Assert.Equal(
            SideEnd.Joined,
            Shape(grabber)[Back].End
        );
        Assert.Equal(
            SideEnd.Open,
            Shape(main)[Right].End
        );
    }

    [Fact]
    public void RotatingGrabberRunsToItsExitOnly()
    {
        Belt grabber = Place(
            0,
            0,
            BeltKind.RotatingGrabber,
            Direction.North
        );
        SetExit(
            grabber,
            Side.Right
        );

        Assert.Equal(
            SideEnd.Closed,
            Shape(grabber)[Front].End
        );
        Assert.Equal(
            SideEnd.Round,
            Shape(grabber)[Right].End
        );
        Assert.Equal(
            SideEnd.Closed,
            Shape(grabber)[Left].End
        );
    }

    [Theory]
    [InlineData(0.42f, 0.42f)]
    [InlineData(0.95f, 0.95f)]
    [InlineData(0.1f, BeltSizes.CornerReach)]
    [InlineData(9f, BeltSizes.LongestReach)]
    public void BeltTouchesTheBuildingInFrontAndHasAGateThere(
        float wall,
        float reach
    )
    {
        Belt belt = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );

        PieceShape shape = PieceShaper.Of(
            Network,
            belt,
            direction => direction == Direction.East ? wall : null
        );

        Assert.Equal(
            new SideShape(
                SideEnd.Building,
                reach
            ),
            shape[Front]
        );
        Assert.True(PieceShaper.HasGate(
            belt.Kind,
            Front,
            shape[Front]
        ));
        Assert.False(PieceShaper.HasGate(
            belt.Kind,
            Back,
            shape[Back]
        ));
    }

    [Fact]
    public void ConveyorHasNoGateAtABuildingItOnlyPasses()
    {
        Belt belt = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );

        PieceShape shape = PieceShaper.Of(
            Network,
            belt,
            direction => direction == Direction.East ? null : 0.5f
        );

        Assert.All(
            Enumerable.Range(
                0,
                4
            ),
            turns => Assert.NotEqual(
                SideEnd.Building,
                shape[turns].End
            )
        );
    }

    [Fact]
    public void EveryPieceButTeleportersCanHaveAGateWhereItServesBuildings()
    {
        foreach (BeltKind kind in All<BeltKind>())
        {
            for (int look = 0; look < PieceLooks.Count(kind); look++)
            {
                List<int> sides = PieceShaper.GateSides(
                    kind,
                    look
                ).ToList();
                Assert.Equal(
                    kind == BeltKind.Teleporter,
                    sides.Count == 0
                );
                Assert.True(PieceShaper.GateOf(kind) == null || sides.Contains(PieceShaper.GateOf(kind).Value));
            }
        }

        Assert.Equal(
            new[] { Front, Right, Left },
            PieceShaper.GateSides(
                BeltKind.Sorter,
                0
            )
        );
        Assert.Equal(
            new[] { Front, Back },
            PieceShaper.GateSides(
                BeltKind.Grabber,
                0
            )
        );
        Assert.Equal(
            new[] { Front },
            PieceShaper.GateSides(
                BeltKind.Conveyor,
                0
            )
        );
    }

    [Fact]
    public void NeighboursAlwaysAgreeWhetherTheyAreJoined()
    {
        Random random = new(7);
        BeltKind[] kinds = All<BeltKind>();
        for (int round = 0; round < 300; round++)
        {
            var network = new BeltNetwork();
            for (int i = 0; i < 9; i++)
            {
                Belt belt = Place(
                    network,
                    At(
                        i % 3,
                        i / 3
                    ),
                    kinds[random.Next(kinds.Length)],
                    (Direction)random.Next(4)
                );
                SetLook(
                    network,
                    belt,
                    random.Next(PieceLooks.Count(belt.Kind))
                );
            }

            foreach (Belt belt in network.Belts)
            {
                PieceShape shape = PieceShaper.Of(
                    network,
                    belt,
                    _ => null
                );
                for (int turns = 0; turns < 4; turns++)
                {
                    Direction direction = belt.Facing.Turn(turns);
                    Belt neighbour = network.At(belt.Cell.Step(direction));
                    bool isJoined = IsJoined(shape[turns].End);
                    if (neighbour == null)
                    {
                        Assert.False(isJoined);
                        continue;
                    }

                    PieceShape other = PieceShaper.Of(
                        network,
                        neighbour,
                        _ => null
                    );
                    SideEnd facing = other[direction.Opposite().TurnsFrom(neighbour.Facing)].End;
                    Assert.Equal(
                        isJoined,
                        IsJoined(facing)
                    );
                    Assert.Equal(
                        shape[turns].End == SideEnd.Straight,
                        facing == SideEnd.Straight
                    );
                    Assert.False(shape[turns].End is SideEnd.Joined or SideEnd.Hub && facing != SideEnd.Open);
                    Assert.False(shape[turns].End == SideEnd.Open && facing == SideEnd.Open);
                    Assert.Equal(
                        shape[turns].End == SideEnd.Hub,
                        facing == SideEnd.Open && PieceLooks.Middle(neighbour.Kind) == PieceMiddle.Round
                    );
                }
            }
        }
    }

    [Fact]
    public void BeltsRunUpToARoundPiece()
    {
        Belt before = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Belt round = Place(
            1,
            0,
            BeltKind.RoundRobin,
            Direction.East
        );
        Belt after = Place(
            2,
            0,
            BeltKind.Conveyor,
            Direction.East
        );

        Assert.Equal(
            new SideShape(
                SideEnd.Hub,
                BeltSizes.HubReach
            ),
            Shape(before)[Front]
        );
        Assert.Equal(
            new SideShape(
                SideEnd.Hub,
                BeltSizes.HubReach
            ),
            Shape(after)[Back]
        );
        Assert.Equal(
            SideEnd.Open,
            Shape(round)[Back].End
        );
        Assert.Equal(
            SideEnd.Open,
            Shape(round)[Front].End
        );
        Assert.Equal(
            SideEnd.Closed,
            Shape(round)[Left].End
        );
    }

    [Fact]
    public void TeleportersConnectToGrabbersButNotToBeltsThatLeadAway()
    {
        Belt teleporter = Place(
            1,
            0,
            BeltKind.Teleporter,
            Direction.East
        );
        Belt away = Place(
            2,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Belt grabber = Place(
            1,
            1,
            BeltKind.Grabber,
            Direction.North
        );

        Assert.Equal(
            SideEnd.Round,
            Shape(away)[Back].End
        );
        Assert.Equal(
            SideEnd.Hub,
            Shape(grabber)[Back].End
        );
        Assert.True(Shape(grabber)[Back].IsGrabbedFrom);
        Assert.Equal(
            SideEnd.Closed,
            Shape(teleporter)[Front].End
        );
        Assert.Equal(
            SideEnd.Open,
            Shape(teleporter)[Left].End
        );
    }

    [Fact]
    public void BasketsAreOpenToTheBeltsThatLeadIn()
    {
        Belt stacker = Place(
            1,
            0,
            BeltKind.Stacker,
            Direction.East
        );
        Place(
            2,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Assert.Equal(
            new[] { Back },
            PieceShaper.OpenSides(Shape(stacker))
        );

        Place(
            1,
            1,
            BeltKind.Conveyor,
            Direction.South
        );
        Assert.Equal(
            new[] { Left },
            PieceShaper.OpenSides(Shape(stacker))
        );

        Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Assert.Equal(
            new[] { Back, Left },
            PieceShaper.OpenSides(Shape(stacker))
        );
    }

    [Fact]
    public void RotatingGrabberHasAGateOnlyWhereItGrabs()
    {
        Belt grabber = Place(
            0,
            0,
            BeltKind.RotatingGrabber,
            Direction.East
        );
        Assert.Empty(GatesOf(
            grabber,
            _ => null
        ));
        Assert.Equal(
            new[] { Back },
            GatesOf(
                grabber,
                direction => direction == Direction.West ? 0.5f : null
            )
        );

        Belt behind = Place(
            -1,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Assert.Empty(GatesOf(
            grabber,
            _ => null
        ));

        Place(
            Network,
            behind.Cell,
            BeltKind.Conveyor,
            Direction.North
        );
        Assert.Equal(
            new[] { Back },
            GatesOf(
                grabber,
                _ => null
            )
        );
    }

    [Theory]
    [InlineData(BeltKind.Conveyor, true)]
    [InlineData(BeltKind.Stacker, true)]
    [InlineData(BeltKind.RotatingGrabber, true)]
    [InlineData(BeltKind.Grabber, false)]
    [InlineData(BeltKind.SmartGrabber, false)]
    public void SplittersHaveAStopperUnlessAGateIsNext(
        BeltKind next,
        bool hasStopper
    )
    {
        Belt splitter = Place(
            0,
            0,
            BeltKind.Splitter,
            Direction.East
        );
        Place(
            1,
            0,
            next,
            Direction.East
        );

        Assert.Equal(
            hasStopper,
            PieceShaper.HasStopper(
                splitter.Kind,
                Front,
                Shape(splitter)[Front]
            )
        );
        Assert.False(PieceShaper.HasStopper(
            splitter.Kind,
            Front,
            PieceShaper.Of(
                Network,
                Place(
                    0,
                    5,
                    BeltKind.Splitter,
                    Direction.East
                ),
                _ => 0.5f
            )[Front]
        ));
    }

    [Fact]
    public void GatesStopPeopleUnlessABuildingDoes()
    {
        Belt splitter = Place(
            0,
            0,
            BeltKind.Splitter,
            Direction.East
        );
        Belt grabber = Place(
            0,
            5,
            BeltKind.Grabber,
            Direction.East
        );
        Belt conveyor = Place(
            0,
            9,
            BeltKind.Conveyor,
            Direction.East
        );
        PieceShape atBuilding = PieceShaper.Of(
            Network,
            grabber,
            _ => 0.5f
        );

        Assert.Equal(
            new[] { Front },
            PieceShaper.BlockedSides(
                splitter.Kind,
                Shape(splitter)
            )
        );
        Assert.Equal(
            new[] { Back },
            PieceShaper.BlockedSides(
                grabber.Kind,
                Shape(grabber)
            )
        );
        Assert.Empty(PieceShaper.BlockedSides(
            grabber.Kind,
            atBuilding
        ));
        Assert.Empty(PieceShaper.BlockedSides(
            conveyor.Kind,
            Shape(conveyor)
        ));
    }

    /// <summary>Returns the sides on which a piece has gates.</summary>
    private int[] GatesOf(
        Belt belt,
        Func<Direction, float?> wall
    )
    {
        PieceShape shape = PieceShaper.Of(
            Network,
            belt,
            wall
        );
        return Enumerable.Range(
            0,
            4
        ).Where(turns => PieceShaper.HasGate(
            belt.Kind,
            turns,
            shape[turns]
        )).ToArray();
    }

    /// <summary>Returns the shape of a piece in a town without buildings.</summary>
    private PieceShape Shape(Belt belt)
    {
        return PieceShaper.Of(
            Network,
            belt,
            _ => null
        );
    }
}
