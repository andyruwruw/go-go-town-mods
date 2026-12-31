using System.Collections.Generic;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

public sealed class TeleporterPairTests : BeltTestBase
{
    private static void AssertPair(
        Belt first,
        Belt second
    )
    {
        Assert.Same(
            second,
            first.Partner
        );
        Assert.Same(
            first,
            second.Partner
        );
    }

    [Fact]
    public void TwoOfOneColorAreAPairAndOneIsNot()
    {
        Belt a = Add(
            1,
            0
        );
        Assert.Null(a.Partner);

        Belt other = Add(
            2,
            1
        );
        Assert.Null(a.Partner);
        Assert.Null(other.Partner);

        Belt b = Add(
            3,
            0
        );
        AssertPair(
            a,
            b
        );
        Assert.Null(other.Partner);
    }

    [Fact]
    public void EveryTwoOfOneColorAreAPair()
    {
        Belt a = Add(
            4239,
            0
        );
        Belt b = Add(
            6164,
            0
        );
        Belt c = Add(
            6171,
            0
        );
        Belt d = Add(
            11253,
            0
        );
        Belt e = Add(
            23334,
            0
        );
        Belt f = Add(
            23336,
            0
        );

        AssertPair(
            a,
            b
        );
        AssertPair(
            c,
            d
        );
        AssertPair(
            e,
            f
        );
    }

    [Fact]
    public void NewOnesLeaveAPairAlone()
    {
        Belt high = Add(
            30,
            0
        );
        Belt middle = Add(
            20,
            0
        );
        Belt low = Add(
            10,
            0
        );

        AssertPair(
            high,
            middle
        );
        Assert.Null(low.Partner);

        Belt lowest = Add(
            5,
            0
        );

        AssertPair(
            high,
            middle
        );
        AssertPair(
            low,
            lowest
        );
    }

    [Fact]
    public void WhenOneIsDeletedItsPartnerFindsAnother()
    {
        Belt a = Add(
            1,
            0
        );
        Belt b = Add(
            2,
            0
        );
        Belt c = Add(
            3,
            0
        );

        Network.Remove(b.Id);
        AssertPair(
            a,
            c
        );
        Assert.Null(b.Partner);

        Network.Remove(a.Id);
        Assert.Null(c.Partner);
    }

    [Fact]
    public void ChangingTheColorChangesThePair()
    {
        Belt a = Add(
            1,
            0
        );
        Belt b = Add(
            2,
            0
        );
        Belt c = Add(
            3,
            4
        );

        SetLook(
            Network,
            b,
            4
        );
        Assert.Null(a.Partner);
        AssertPair(
            b,
            c
        );

        SetLook(
            Network,
            a,
            4
        );
        Assert.Null(a.Partner);
        AssertPair(
            b,
            c
        );
    }

    [Fact]
    public void ANewActorIdKeepsThePair()
    {
        Belt a = Add(
            1,
            0
        );
        Belt b = Add(
            2,
            0
        );
        Belt c = Add(
            3,
            0
        );

        Network.ChangeId(
            1,
            9
        );

        AssertPair(
            a,
            b
        );
        Assert.Null(c.Partner);
    }

    [Theory]
    [InlineData(1, 2, 3, 4)]
    [InlineData(4, 3, 2, 1)]
    [InlineData(2, 4, 1, 3)]
    [InlineData(3, 1, 4, 2)]
    public void PairsAreTheSameAfterLoading(params int[] order)
    {
        Add(
            1,
            0
        );
        Add(
            4,
            0
        );
        Add(
            2,
            0
        );
        Add(
            3,
            0
        );

        Load(order);

        AssertPair(
            Network.Find(1),
            Network.Find(4)
        );
        AssertPair(
            Network.Find(2),
            Network.Find(3)
        );
    }

    [Fact]
    public void PairsStayTogetherWhenLoadingChangesAnActorId()
    {
        Add(
            1,
            0
        );
        Add(
            4,
            0
        );
        Dictionary<int, BeltState> saved = Network.Save();

        Network.Load(saved);
        Network.ChangeId(
            4,
            9
        );
        Load(
            saved: null,
            1,
            2,
            9,
            3
        );

        AssertPair(
            Network.Find(1),
            Network.Find(9)
        );
        AssertPair(
            Network.Find(2),
            Network.Find(3)
        );
    }

    [Fact]
    public void APartnerThatIsDeletedBeforeItComesBackIsNotAwaited()
    {
        Add(
            1,
            0
        );
        Add(
            2,
            0
        );
        Network.Load(Network.Save());
        Belt a = Add(
            1,
            0
        );
        Belt c = Add(
            3,
            0
        );
        Assert.Null(a.Partner);
        Assert.Equal(
            2,
            Network.Save()[1].Partner
        );

        Network.Remove(2);

        AssertPair(
            a,
            c
        );
    }

    private void Load(params int[] order)
    {
        Load(
            Network.Save(),
            order
        );
    }

    private void Load(
        Dictionary<int, BeltState> saved,
        params int[] order
    )
    {
        if (saved != null)
        {
            Network.Load(saved);
        }

        foreach (int id in order)
        {
            Add(
                id,
                0
            );
        }
    }

    private Belt Add(
        int id,
        int color
    )
    {
        return Network.Put(
            id,
            BeltKind.Teleporter,
            At(
                id,
                0
            ),
            Direction.North,
            new PieceSetup
            {
                Look = color,
            }
        );
    }
}
