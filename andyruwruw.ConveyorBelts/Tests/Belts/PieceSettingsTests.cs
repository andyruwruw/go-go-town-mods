using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

/// <summary>What the game's Manage menu offers and stores for pieces, and how it is compared and written.</summary>
public sealed class PieceSettingsTests
{
    private static BeltKind[] BeltTestKinds()
    {
        return System.Enum.GetValues<BeltKind>();
    }

    private static PieceSetup Items(string front)
    {
        return new PieceSetup
        {
            Items = new Dictionary<Side, string>
            {
                [Side.Front] = front,
            },
        };
    }

    [Fact]
    public void StoredPositionsKeepTheirAmounts()
    {
        Assert.Equal(
            new[] { 2, 3, 4, 5, 6, 8, 10, 15, 20 },
            StackSizes.For(BeltKind.Stacker)
        );
        Assert.Equal(
            new[] { 1, 2, 3, 4, 5, 6, 8, 10 },
            StackSizes.For(BeltKind.Splitter)
        );
    }

    [Theory]
    [InlineData(BeltKind.Stacker, 5)]
    [InlineData(BeltKind.Splitter, 1)]
    [InlineData(BeltKind.Conveyor, 1)]
    public void NewPiecesStartWithTheirDefault(
        BeltKind kind,
        int amount
    )
    {
        Assert.Equal(
            amount,
            StackSizes.At(
                kind,
                StackSizes.DefaultIndex(kind)
            )
        );
    }

    [Theory]
    [InlineData(-1, 2)]
    [InlineData(0, 2)]
    [InlineData(8, 20)]
    [InlineData(99, 20)]
    public void UnknownPositionsCountAsTheNearestAmount(
        int index,
        int amount
    )
    {
        Assert.Equal(
            amount,
            StackSizes.At(
                BeltKind.Stacker,
                index
            )
        );
    }

    [Fact]
    public void OnlySmartGrabbersAndSortersHaveSlots()
    {
        Assert.Equal(
            new[] { Side.Front },
            ItemSlots.Of(BeltKind.SmartGrabber)
        );
        Assert.Equal(
            new[] { Side.Left, Side.Front, Side.Right },
            ItemSlots.Of(BeltKind.Sorter)
        );
        Assert.Empty(ItemSlots.Of(BeltKind.Grabber));
        Assert.Empty(ItemSlots.Of(BeltKind.Stacker));
    }

    [Fact]
    public void StoredSlotsKeepTheirSides()
    {
        Assert.Equal(
            new[] { 4, 1, 2 },
            ItemSlots.Of(BeltKind.Sorter).Select(ItemSlots.IdOf)
        );
        Assert.All(
            ItemSlots.Of(BeltKind.Sorter),
            side => Assert.Equal(
                side,
                ItemSlots.SideOf(ItemSlots.IdOf(side))
            )
        );
    }

    [Fact]
    public void SetupsDifferByLookAmountAndItems()
    {
        PieceSetup plank = Items("Plank");

        Assert.True(PieceSetup.Plain.IsSameAs(new PieceSetup()));
        Assert.True(plank.IsSameAs(Items("Plank")));
        Assert.False(plank.IsSameAs(Items("Stone")));
        Assert.False(plank.IsSameAs(PieceSetup.Plain));
        Assert.False(PieceSetup.Plain.IsSameAs(plank));
        Assert.False(plank.IsSameAs(new PieceSetup
        {
            Items = new Dictionary<Side, string>
            {
                [Side.Left] = "Plank",
            },
        }));
        Assert.False(PieceSetup.Plain.IsSameAs(new PieceSetup
        {
            Look = 1,
        }));
        Assert.False(PieceSetup.Plain.IsSameAs(new PieceSetup
        {
            Amount = 2,
        }));
    }

    [Theory]
    [InlineData(BeltKind.SmartGrabber, Side.Front, "WOOD", true, "WOOD")]
    [InlineData(BeltKind.SmartGrabber, Side.Front, null, false, "ANY ITEM")]
    [InlineData(BeltKind.Sorter, Side.Left, "WOOD", true, "LEFT: WOOD")]
    [InlineData(BeltKind.Sorter, Side.Front, null, true, "FRONT: THE REST")]
    [InlineData(BeltKind.Sorter, Side.Right, null, false, "RIGHT: ANY ITEM")]
    public void SlotsSayWhatTheyTake(
        BeltKind kind,
        Side side,
        string item,
        bool isAnySet,
        string expected
    )
    {
        Assert.Equal(
            expected,
            PieceText.Slot(
                kind,
                side,
                item,
                isAnySet
            )
        );
    }

    [Fact]
    public void EverySettingHasATitle()
    {
        Assert.All(
            BeltTestKinds(),
            kind => Assert.Equal(
                StackSizes.For(kind).Count > 0 || ItemSlots.Of(kind).Count > 0,
                PieceText.Setting(kind).Length > 0
            )
        );
    }
}
