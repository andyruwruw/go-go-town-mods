using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.MoreServiceEmployees.Core;
using Xunit;

namespace GoGoTownMods.Tests.MoreServiceEmployees;

public class ExtraSlotGuidsTests
{
    [Fact]
    public void Create_ReturnsRequestedCount()
    {
        List<int> guids = ExtraSlotGuids.Create(
            new[] { 1, 2, 3 },
            4
        );

        Assert.Equal(
            4,
            guids.Count
        );
    }

    [Fact]
    public void Create_IsDeterministic()
    {
        int[] vanilla = { 10, 20 };

        Assert.Equal(
            ExtraSlotGuids.Create(
                vanilla,
                3
            ),
            ExtraSlotGuids.Create(
                vanilla,
                3
            )
        );
    }

    [Fact]
    public void Create_StartsAtBase()
    {
        Assert.Equal(
            ExtraSlotGuids.Base,
            ExtraSlotGuids.Create(
                new[] { 1 },
                1
            ).Single()
        );
    }

    [Fact]
    public void Create_SkipsVanillaGuids()
    {
        int[] vanilla = { ExtraSlotGuids.Base, ExtraSlotGuids.Base + 2 };

        List<int> guids = ExtraSlotGuids.Create(
            vanilla,
            3
        );

        Assert.Equal(
            new[] { ExtraSlotGuids.Base + 1, ExtraSlotGuids.Base + 3, ExtraSlotGuids.Base + 4 },
            guids
        );
    }

    [Fact]
    public void Create_GuidsAreUnique()
    {
        List<int> guids = ExtraSlotGuids.Create(
            new int[0],
            5
        );

        Assert.Equal(
            guids.Count,
            guids.Distinct().Count()
        );
    }

    [Fact]
    public void Create_ZeroCount_ReturnsEmpty()
    {
        Assert.Empty(ExtraSlotGuids.Create(
            new[] { 1 },
            0
        ));
    }

    [Fact]
    public void Create_PrefixIsStableWhenCountGrows()
    {
        int[] vanilla = { 7 };

        Assert.Equal(
            ExtraSlotGuids.Create(
                vanilla,
                2
            ),
            ExtraSlotGuids.Create(
                vanilla,
                5
            ).Take(2)
        );
    }
}
