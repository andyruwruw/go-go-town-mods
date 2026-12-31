using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>What happens to items on teleporters when the pieces around them change.</summary>
public sealed class TeleporterFlowTests : BeltTestBase
{
    private readonly List<string> _nearStorage;

    private readonly List<string> _farStorage;

    private readonly Belt _near;

    private readonly Belt _far;

    /// <summary>Storage, grabber, and teleporter in a row, and the other way around at the far end.</summary>
    public TeleporterFlowTests()
    {
        _nearStorage = Machines.Add(
            At(
                0,
                0
            ),
            20,
            Repeat(
                "Plank",
                5
            )
        );
        _farStorage = Machines.Add(
            At(
                14,
                0
            ),
            1
        );
        Place(
            1,
            0,
            BeltKind.Grabber,
            Direction.East
        );
        _near = Place(
            2,
            0,
            BeltKind.Teleporter,
            Direction.East
        );
        _far = Place(
            12,
            0,
            BeltKind.Teleporter,
            Direction.East
        );
        Place(
            13,
            0,
            BeltKind.Grabber,
            Direction.East
        );
        Run(20f);
        Assert.True(_far.Item?.Teleported);
        Assert.False(_near.Item?.Teleported);
    }

    [Fact]
    public void TurningTheBeltsAroundReversesTheFlowWithoutClearingThePads()
    {
        Turn(1);
        Turn(13);
        _farStorage.Add("Stone");

        Run(60f);

        Assert.Empty(_farStorage);
        Assert.Null(_near.Item);
        Assert.Null(_far.Item);
        Assert.Equal(
            Repeat(
                "Plank",
                5
            ).Append("Stone"),
            _nearStorage.OrderBy(item => item)
        );
    }

    [Fact]
    public void AnItemAPlayerPlacesReversesTheFlowToo()
    {
        Turn(1);
        Network.Remove(Network.At(At(
            13,
            0
        )).Id);
        Run(10f);
        Assert.NotNull(_far.Item);

        BeltNetwork.Place(
            _far,
            "Stone"
        );
        Run(20f);

        Assert.Null(_near.Item);
        Assert.Null(_far.Item);
        Assert.Contains(
            "Stone",
            _nearStorage
        );
    }

    [Fact]
    public void ItemsThatNoGrabberWantsStayWhereTheyCameOut()
    {
        Network.Remove(Network.At(At(
            1,
            0
        )).Id);
        Turn(13);
        SetItem(
            Network,
            Place(
                1,
                0,
                BeltKind.SmartGrabber,
                Direction.West
            ),
            Side.Front,
            "Stone"
        );

        Run(20f);

        Assert.True(_far.Item?.Teleported);
        Assert.NotNull(_near.Item);
    }

    [Fact]
    public void BothEndsCountEveryItemThatMoves()
    {
        int near = _near.Teleports;
        int far = _far.Teleports;

        Network.TakeItem(_far);
        Run(Frame);

        Assert.Equal(
            (near + 1, far + 1),
            (_near.Teleports, _far.Teleports)
        );
    }

    private void Turn(int x)
    {
        Place(
            x,
            0,
            BeltKind.Grabber,
            Direction.West
        );
    }
}
