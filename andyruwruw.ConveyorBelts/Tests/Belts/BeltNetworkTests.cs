using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

public sealed class BeltNetworkTests : BeltTestBase
{
    [Fact]
    public void PiecesAreFoundByIdAndByCell()
    {
        Belt belt = Put(
            7,
            1
        );

        Assert.Same(
            belt,
            Network.Find(7)
        );
        Assert.Same(
            belt,
            Network.At(At(
                1,
                0
            ))
        );
        Assert.Null(Network.Find(8));
        Assert.Null(Network.At(At(
            2,
            0
        )));
    }

    [Fact]
    public void MovedAndTurnedPiecesKeepTheirItemAndSettings()
    {
        Belt belt = Put(
            7,
            1,
            BeltKind.SmartGrabber
        );
        SetItem(
            Network,
            belt,
            Side.Front,
            "Plank"
        );
        Carry((1, 0, "Plank", 2));
        belt = Network.Find(7);

        Belt moved = Network.Put(
            7,
            BeltKind.SmartGrabber,
            At(
                5,
                5
            ),
            Direction.South,
            belt.Setup
        );

        Assert.Same(
            belt,
            moved
        );
        Assert.Equal(
            "2 Plank",
            Carried(
                5,
                5
            )
        );
        Assert.Equal(
            (Direction.South, "Plank"),
            (moved.Facing, moved.Filter())
        );
        Assert.Null(Network.At(At(
            1,
            0
        )));
        Assert.Single(Network.Belts);
    }

    [Fact]
    public void RevisionOnlyRisesWhenSomethingChanged()
    {
        Belt belt = Put(
            7,
            1
        );
        int revision = Network.Revision;

        Put(
            7,
            1
        );
        Assert.Equal(
            revision,
            Network.Revision
        );

        SetUp(
            Network,
            belt,
            new PieceSetup()
        );
        Assert.Equal(
            revision,
            Network.Revision
        );

        Network.Put(
            7,
            BeltKind.Conveyor,
            belt.Cell,
            belt.Facing.Opposite()
        );
        Assert.NotEqual(
            revision,
            Network.Revision
        );
    }

    [Fact]
    public void RemovingAPieceReturnsItWithItsItemAndForgetsItsState()
    {
        Belt belt = Put(
            7,
            1,
            BeltKind.SmartGrabber
        );
        SetItem(
            Network,
            belt,
            Side.Front,
            "Plank"
        );
        Carry((1, 0, "Plank", 3));

        Belt removed = Network.Remove(7);

        Assert.Equal(
            3,
            Network.TakeItem(removed).Count
        );
        Assert.Empty(Network.Belts);
        Assert.Empty(Network.Save());
        Assert.Null(Network.Remove(7));
    }

    [Fact]
    public void WhileTwoPiecesShareACellTheFirstCountsUntilItIsGone()
    {
        Belt first = Put(
            7,
            1
        );
        Belt second = Put(
            8,
            1,
            BeltKind.Stacker
        );

        Assert.Same(
            first,
            Network.At(first.Cell)
        );
        Assert.Single(Network.Belts);

        Network.Remove(7);

        Assert.Same(
            second,
            Network.At(first.Cell)
        );
        Assert.Same(
            second,
            Assert.Single(Network.Belts)
        );
    }

    [Fact]
    public void TwoPiecesCanSwapTheirCells()
    {
        Belt a = Put(
            7,
            1
        );
        Belt b = Put(
            8,
            2
        );

        Put(
            7,
            2
        );
        Assert.Same(
            b,
            Network.At(At(
                2,
                0
            ))
        );
        Put(
            8,
            1
        );

        Assert.Same(
            a,
            Network.At(At(
                2,
                0
            ))
        );
        Assert.Same(
            b,
            Network.At(At(
                1,
                0
            ))
        );
        Assert.Equal(
            2,
            Network.Belts.Count
        );
    }

    [Fact]
    public void ANewActorIdKeepsThePieceAndItsState()
    {
        Belt belt = Put(
            7,
            1
        );
        Carry((1, 0, "Plank", 2));
        belt = Network.Find(7);

        Network.ChangeId(
            7,
            40
        );

        Assert.Null(Network.Find(7));
        Assert.Same(
            belt,
            Network.Find(40)
        );
        Assert.Equal(
            40,
            belt.Id
        );
        Assert.Equal(
            new[] { 40 },
            Network.Save().Keys
        );
    }

    [Fact]
    public void ANewActorIdCanComeBeforeThePiece()
    {
        Network.Load(new Dictionary<int, BeltState>
        {
            [7] = new BeltState
            {
                Item = "Plank",
                Count = 2,
            },
        });

        Network.ChangeId(
            7,
            40
        );
        Put(
            40,
            1
        );

        Assert.Equal(
            "2 Plank",
            Carried(
                1,
                0
            )
        );
    }

    [Fact]
    public void StatesOfMissingPiecesStayInEverySave()
    {
        var states = new Dictionary<int, BeltState>
        {
            [7] = new BeltState
            {
                Item = "Plank",
                Count = 2,
            },
            [8] = new BeltState
            {
                Item = "Stone",
                Count = 1,
            },
        };
        string saved = JsonSerializer.Serialize(states);
        Network.Load(states);
        Put(
            9,
            3
        );

        Assert.Equal(
            saved,
            JsonSerializer.Serialize(Network.Save())
        );

        Belt back = Put(
            8,
            1,
            BeltKind.SmartGrabber
        );
        Assert.Equal(
            "Stone",
            back.Item.Name
        );
        Assert.Equal(
            new[] { 7, 8 },
            Network.Save().Keys.OrderBy(id => id)
        );
    }

    [Fact]
    public void OnlyPiecesThatCarrySomethingAreSaved()
    {
        Belt smart = Put(
            7,
            1,
            BeltKind.SmartGrabber
        );
        SetItem(
            Network,
            smart,
            Side.Front,
            "Plank"
        );
        Put(
            8,
            2,
            BeltKind.Stacker
        );

        Assert.Empty(Network.Save());
    }

    [Fact]
    public void SaveAndLoadRoundTripsThroughJson()
    {
        Put(
            8,
            2,
            BeltKind.Stacker
        );
        Carry((2, 0, "Plank", 4));
        string saved = JsonSerializer.Serialize(new ConveyorData
        {
            Pieces = Network.Save(),
        });

        Reload(JsonSerializer.Deserialize<ConveyorData>(saved).Pieces);

        Assert.Equal(
            saved,
            JsonSerializer.Serialize(new ConveyorData
            {
                Pieces = Network.Save(),
            })
        );
        Assert.Equal(
            "4 Plank",
            Carried(
                2,
                0
            )
        );
    }

    [Fact]
    public void ANewTownHasNoStates()
    {
        Assert.Empty(JsonSerializer.Deserialize<ConveyorData>("{}").Pieces);
    }

    [Fact]
    public void LoadingForgetsThePiecesOfTheLastTown()
    {
        Put(
            7,
            1
        );

        Network.Load(new Dictionary<int, BeltState>());

        Assert.Empty(Network.Belts);
        Assert.Null(Network.Find(7));
    }

    [Fact]
    public void TeleportedItemsStillWaitForAGrabberAfterLoading()
    {
        List<string> target = Machines.Add(
            At(
                5,
                2
            ),
            5
        );
        Network.Put(
            9,
            BeltKind.Grabber,
            At(
                5,
                1
            ),
            Direction.North
        );
        Put(
            7,
            0,
            BeltKind.Teleporter
        );
        Put(
            8,
            5,
            BeltKind.Teleporter
        );

        Reload(new Dictionary<int, BeltState>
        {
            [8] = new BeltState
            {
                Item = "Plank",
                Count = 1,
                Teleported = true,
            },
        });
        Run(5f);

        Assert.Equal(
            new[] { "Plank" },
            target
        );
    }

    private Belt Put(
        int id,
        int x,
        BeltKind kind = BeltKind.Conveyor
    )
    {
        return Network.Put(
            id,
            kind,
            At(
                x,
                0
            ),
            Direction.North
        );
    }
}
