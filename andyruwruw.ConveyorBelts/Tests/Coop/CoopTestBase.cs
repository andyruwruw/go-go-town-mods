using System;
using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using GoGoTownMods.ConveyorBelts.Core.Coop;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>The belts of a host, and a guest who gets the messages about them.</summary>
public abstract class CoopTestBase : BeltTestBase
{
    protected CoopTestBase()
    {
        HostFlow = new BeltFlow(
            Network,
            SpeedOf
        );
        Recorder = new BeltRecorder(
            Network,
            SpeedOf,
            (
                _,
                item
            ) => Origins.TryGetValue(
                item,
                out System.Numerics.Vector3 origin
            ) ? origin : null
        );
        Copy = new BeltCopy(
            new BeltNetwork { IsCopy = true },
            SpeedOf
        );
        Playback = new BeltPlayback(Copy);
    }

    private static string Describe(BeltItem item)
    {
        return item == null ? "-" : $"#{item.Id} {item.Count} {item.Name} {item.Heading} {item.Below} {item.Teleported} {item.IsUndelivered} {item.IsInBuilding}";
    }

    protected static float SpeedOf(BeltKind kind)
    {
        return kind switch
        {
            BeltKind.Conveyor => 1f,
            BeltKind.Sorter => 0.5f,
            _ => 1.7f,
        };
    }

    protected static void AssertSame(
        BeltNetwork host,
        BeltNetwork guest
    )
    {
        List<string> expected = Describe(host);
        List<string> actual = Describe(guest);
        Assert.Equal(
            string.Join(
                "\n",
                expected.Except(actual)
            ),
            string.Join(
                "\n",
                actual.Except(expected)
            )
        );
        foreach (Belt belt in host.Belts)
        {
            Belt copy = guest.Find(belt.Id);
            foreach ((BeltItem item, BeltItem other) in belt.Items.Zip(copy.Items))
            {
                Assert.InRange(
                    other.Travel - item.Travel,
                    -0.005f,
                    0.005f
                );
            }
        }
    }

    private static List<string> Describe(BeltNetwork network)
    {
        return network.Belts.OrderBy(belt => belt.Id).Select(belt => string.Join(
            " | ",
            belt.Id,
            belt.Kind,
            belt.Cell,
            belt.Facing,
            belt.Setup.Look,
            belt.Setup.Amount,
            string.Join(
                ",",
                belt.Setup.Items.OrderBy(item => item.Key)
            ),
            belt.LastFedFrom,
            network.Belts.Contains(belt.Partner) ? belt.Partner.Id : null,
            belt.Teleports,
            Describe(belt.Item),
            Describe(belt.Joining),
            Describe(belt.Leaving),
            Describe(belt.OnTop)
        )).ToList();
    }

    protected BeltFlow HostFlow { get; }

    private protected BeltRecorder Recorder { get; }

    private protected BeltCopy Copy { get; }

    private protected BeltPlayback Playback { get; }

    protected Dictionary<BeltItem, System.Numerics.Vector3> Origins { get; } = new();

    protected BeltNetwork Guest => Copy.Network;

    /// <summary>Sends messages as bytes, and returns the length of the longest one.</summary>
    private protected int Send(
        IEnumerable<BeltBatch> batches,
        BeltPlayback playback
    )
    {
        int longest = 0;
        foreach (BeltBatch batch in batches)
        {
            byte[] data = CoopMessage.Write(batch);
            Assert.True(CoopMessage.TryRead(
                data,
                out BeltBatch received
            ));
            playback.Add(received);
            longest = Math.Max(
                longest,
                data.Length
            );
        }

        return longest;
    }

    protected void Join()
    {
        Recorder.Record(0f);
        Recorder.Take();
        Send(
            Recorder.TakeAll(),
            Playback
        );
        Playback.Skip();
    }

    protected void Step(float cells)
    {
        HostFlow.Step(
            cells,
            cells,
            Machines
        );
        Recorder.Record(cells);
    }

    protected void Sync()
    {
        Send(
            Recorder.Take(),
            Playback
        );
        Playback.Skip();
    }

    protected void AssertSame()
    {
        AssertSame(
            Network,
            Guest
        );
    }
}
