using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using GoGoTownMods.ConveyorBelts.Core;
using GoGoTownMods.ConveyorBelts.Core.Coop;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

public sealed class BeltPlaybackTests : CoopTestBase
{
    private static readonly string[] Names = { "Wood", "Stone", "Brick" };

    [Fact]
    public void Guests_see_the_pieces_and_items_that_were_there_before_them()
    {
        Belt belt = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        BeltNetwork.Place(
            belt,
            "Wood"
        );
        Join();
        AssertSame();
        Assert.Equal(
            "Wood",
            Guest.Find(belt.Id).Item.Name
        );
    }

    [Fact]
    public void An_item_stays_the_same_object_on_its_way_over_the_pieces()
    {
        for (int x = 0; x < 4; x++)
        {
            Place(
                x,
                0,
                BeltKind.Conveyor,
                Direction.East
            );
        }

        Join();
        BeltNetwork.Place(
            Network.At(At(
                0,
                0
            )),
            "Wood"
        );
        Step(0f);
        Sync();
        BeltItem item = Guest.Belts.Single(belt => belt.Item != null).Item;
        for (int i = 0; i < 60; i++)
        {
            Step(0.1f);
        }

        Sync();
        AssertSame();
        Assert.Same(
            item,
            Guest.At(At(
                3,
                0
            )).Item
        );
    }

    [Fact]
    public void Nothing_is_written_down_while_items_only_move_along()
    {
        Belt belt = Place(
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
        BeltNetwork.Place(
            belt,
            "Wood"
        );
        Step(0.01f);
        Recorder.Take();
        for (int i = 0; i < 50; i++)
        {
            Step(0.01f);
        }

        Assert.Empty(Recorder.Take().SelectMany(batch => batch.Steps));
    }

    [Fact]
    public void Guests_hear_once_where_an_item_came_from()
    {
        Belt belt = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        Join();
        var places = new List<(int Id, string Item, Vector3 Place)>();
        Copy.Appeared += (
            piece,
            item,
            place
        ) => places.Add((piece.Id, item.Name, place));
        Origins[BeltNetwork.Place(
            belt,
            "Wood"
        )] = new Vector3(
            1f,
            2f,
            3f
        );
        Step(0.1f);
        Sync();
        SetLook(
            Network,
            belt,
            1
        );
        Step(0.1f);
        Sync();
        Assert.Equal(
            (belt.Id, "Wood", new Vector3(
                1f,
                2f,
                3f
            )),
            Assert.Single(places)
        );
    }

    [Fact]
    public void A_guest_who_joins_later_sees_the_same_as_the_first_one()
    {
        for (int x = 0; x < 3; x++)
        {
            Place(
                x,
                0,
                BeltKind.Conveyor,
                Direction.East
            );
        }

        Join();
        BeltNetwork.Place(
            Network.At(At(
                0,
                0
            )),
            "Wood"
        );
        Step(0.3f);
        Step(0.3f);
        Sync();
        var late = new BeltCopy(
            new BeltNetwork { IsCopy = true },
            SpeedOf
        );
        var playback = new BeltPlayback(late);
        Send(
            Recorder.TakeAll(),
            playback
        );
        for (int i = 0; i < 5; i++)
        {
            Step(0.3f);
        }

        List<BeltBatch> batches = Recorder.Take();
        Send(
            batches,
            Playback
        );
        Send(
            batches,
            playback
        );
        Playback.Skip();
        playback.Skip();
        AssertSame();
        AssertSame(
            Network,
            late.Network
        );
    }

    [Fact]
    public void Messages_before_the_first_one_are_left_alone()
    {
        Belt belt = Place(
            0,
            0,
            BeltKind.Conveyor,
            Direction.East
        );
        BeltNetwork.Place(
            belt,
            "Wood"
        );
        Step(0.1f);
        Sync();
        Assert.Empty(Guest.Belts);
    }

    [Fact]
    public void Everything_fits_in_messages_of_the_allowed_length()
    {
        for (int x = 0; x < 40; x++)
        {
            for (int y = 0; y < 40; y++)
            {
                Belt belt = Place(
                    x,
                    y,
                    BeltKind.Sorter,
                    Direction.East
                );
                SetItem(
                    Network,
                    belt,
                    Side.Left,
                    $"ResourceTypeSO_WithAVeryLongNameOfAnItem_{x}_{y}"
                );
                BeltNetwork.Place(
                    belt,
                    $"ResourceTypeSO_AnotherVeryLongNameOfAnItem_{x}_{y}"
                );
            }
        }

        Recorder.Record(0f);
        int longest = Send(
            Recorder.Take(),
            Playback
        );
        longest = Math.Max(
            longest,
            Send(
                Recorder.TakeAll(),
                Playback
            )
        );
        Playback.Skip();
        AssertSame();
        Assert.InRange(
            longest,
            1,
            32 * 1024
        );
    }

    [Fact]
    public void Playing_stays_a_moment_behind_and_never_stops_or_jumps()
    {
        const float frame = 1f / 60f;
        const float speed = 2f;
        Join();
        var steps = new List<float>();
        var waiting = new Queue<(int Frame, List<BeltBatch> Batches)>();
        var random = new Random(3);
        int arrives = 0;
        for (int i = 0; i < 1200; i++)
        {
            Step(frame * speed);
            if (i % 6 == 0)
            {
                arrives = Math.Max(
                    arrives,
                    i + 3 + random.Next(5)
                );
                waiting.Enqueue((arrives, Recorder.Take()));
            }

            while (waiting.TryPeek(out (int Frame, List<BeltBatch> Batches) next) && next.Frame <= i)
            {
                Send(
                    waiting.Dequeue().Batches,
                    Playback
                );
            }

            steps.Add(Playback.Play(
                frame,
                speed
            ));
        }

        Assert.All(
            steps.Skip(120),
            step => Assert.InRange(
                step,
                frame * speed * 0.4f,
                frame * speed * 1.6f
            )
        );
        Assert.InRange(
            steps.Skip(120).Average(),
            frame * speed * 0.97f,
            frame * speed * 1.03f
        );
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(12)]
    [InlineData(13)]
    [InlineData(14)]
    [InlineData(15)]
    [InlineData(16)]
    [InlineData(17)]
    [InlineData(18)]
    [InlineData(19)]
    [InlineData(20)]
    [InlineData(21)]
    [InlineData(22)]
    [InlineData(23)]
    [InlineData(24)]
    public void A_guest_sees_everything_that_happens_in_a_busy_town(int seed)
    {
        const int size = 7;
        var random = new Random(seed);
        Machines.Wall = 0.6f;
        for (int i = 0; i < 6; i++)
        {
            Machines.Add(
                At(
                    random.Next(size),
                    random.Next(size)
                ),
                random.Next(
                    5,
                    60
                ),
                Repeat(
                    Names[random.Next(Names.Length)],
                    random.Next(40)
                )
            );
        }

        Join();
        for (int turn = 0; turn < 400; turn++)
        {
            Change(
                random,
                size
            );
            int steps = random.Next(
                1,
                8
            );
            for (int i = 0; i < steps; i++)
            {
                Step((float)random.NextDouble() * 0.3f);
            }

            Sync();
            AssertSame();
        }

        Assert.Contains(
            Network.Belts,
            belt => belt.Items.Any()
        );
    }

    private void Change(
        Random random,
        int size
    )
    {
        Cell cell = At(
            random.Next(size),
            random.Next(size)
        );
        Belt belt = Network.At(cell);
        switch (random.Next(8))
        {
            case 0 when belt != null:
                Network.Remove(belt.Id);
                break;
            case 1 when belt != null:
                SetUp(
                    Network,
                    belt,
                    new PieceSetup
                    {
                        Look = random.Next(2),
                        Amount = random.Next(
                            1,
                            5
                        ),
                        Items = new Dictionary<Side, string> { [Side.Front] = Names[random.Next(Names.Length)] },
                    }
                );
                break;
            case 2 when belt != null:
                Network.TakeItem(belt);
                break;
            case 3 when belt != null:
                Network.Put(
                    belt.Id,
                    belt.Kind,
                    At(
                        random.Next(size),
                        random.Next(size)
                    ),
                    belt.Facing,
                    belt.Setup
                );
                break;
            case 4 or 5 when belt != null:
                BeltNetwork.Place(
                    belt,
                    Names[random.Next(Names.Length)]
                );
                break;
            default:
                BeltKind[] kinds = All<BeltKind>();
                Place(
                    cell.X,
                    cell.Y,
                    kinds[random.Next(kinds.Length)],
                    All<Direction>()[random.Next(4)]
                );
                break;
        }
    }
}
