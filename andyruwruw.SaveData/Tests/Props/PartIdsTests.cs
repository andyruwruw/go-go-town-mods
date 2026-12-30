using System;
using System.Linq;
using GoGoTownMods.SaveData.Core.Props;
using Xunit;

namespace GoGoTownMods.Tests.SaveData.Props;

/// <summary>The IDs that parts of a stored object get when it is created again.</summary>
public sealed class PartIdsTests
{
    /// <summary>A hall with two wings, each with a door, and an apple in the first.</summary>
    private static ActorRecord Building()
    {
        ActorRecord building = Part(
            10,
            "hall"
        );
        building.Parts.Add(Part(
            11,
            "wing"
        ));
        building.Parts.Add(Part(
            13,
            "wing"
        ));
        building.Parts[0].Parts.Add(Part(
            12,
            "door"
        ));
        building.Parts[1].Parts.Add(Part(
            14,
            "door"
        ));
        building.Parts[0].Items.Add(Part(
            20,
            "apple"
        ));
        return building;
    }

    private static ActorRecord Part(
        int actor,
        string type
    )
    {
        return new ActorRecord
        {
            Actor = actor,
            Type = type,
        };
    }

    [Fact]
    public void Parts_GetTheirOldIds_InTheOrderTheGameMakesThem()
    {
        var ids = new PartIds(Building());

        Assert.Equal(
            new[] { 11, 12, 13, 14 },
            new[] { "wing", "door", "wing", "door" }.Select(type => ids.Take(
                type,
                _ => false
            ))
        );
    }

    [Fact]
    public void AnIdThatIsTaken_IsSkipped_AndNotGivenToTheNextPart()
    {
        var ids = new PartIds(Building());
        Func<int, bool> isTaken = id => id == 11;

        Assert.Equal(
            PartIds.Any,
            ids.Take(
                "wing",
                isTaken
            )
        );
        Assert.Equal(
            13,
            ids.Take(
                "wing",
                isTaken
            )
        );
    }

    [Theory]
    [InlineData("hall")]
    [InlineData("apple")]
    [InlineData("chimney")]
    public void TheObjectItself_ItsItems_AndUnknownParts_GetNone(string type)
    {
        Assert.Equal(
            PartIds.Any,
            new PartIds(Building()).Take(
                type,
                _ => false
            )
        );
    }

    [Fact]
    public void MorePartsThanStored_GetNone()
    {
        var ids = new PartIds(Building());
        ids.Take(
            "wing",
            _ => false
        );
        ids.Take(
            "wing",
            _ => false
        );

        Assert.Equal(
            PartIds.Any,
            ids.Take(
                "wing",
                _ => false
            )
        );
    }

    [Fact]
    public void WithContents_FindsPartsAndItemsHoweverDeep()
    {
        Assert.Equal(
            new[] { 10, 11, 12, 20, 13, 14 },
            Building().WithContents().Select(record => record.Actor)
        );
    }
}
