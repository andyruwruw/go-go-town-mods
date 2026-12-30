using GoGoTownMods.SaveData;
using GoGoTownMods.SaveData.Core.Props;
using GoGoTownMods.SaveData.Core.Serialization;
using GoGoTownMods.Tests.SaveData.Api;
using Xunit;

namespace GoGoTownMods.Tests.SaveData.Props;

/// <summary>What is stored for the objects of a mod.</summary>
public sealed class ActorsDataTests
{
    [Fact]
    public void ObjectsWithParts_CanBeStored()
    {
        SaveDataEntry<ActorsData> entry = new EntryRegistry(new FakeEntryHost()).Open<ActorsData>(
            "me.mod",
            ActorsData.Key,
            null
        );

        Assert.Empty(entry.Value.Actors);
    }

    [Fact]
    public void ObjectsWithParts_AreReadBackAsTheyWere()
    {
        var data = new ActorsData();
        data.Actors.Add(new ActorRecord
        {
            Actor = 12,
            Type = "belt",
            Level = "town",
            X = 3,
            Y = -4,
            Rotation = 90,
            Components = { ["Core.Actors.Modules.StorageModule"] = "AQID" },
        });
        data.Actors[0].Parts.Add(new ActorRecord
        {
            Actor = 13,
            Type = "lamp",
            Rotation = 180,
        });
        data.Actors[0].Stored.Add(21);
        data.Actors[0].Items.Add(new ActorRecord
        {
            Actor = 21,
            Type = "apple",
        });

        var serializer = new SaveDataSerializer();
        var read = (ActorsData)serializer.Deserialize(
            typeof(ActorsData),
            serializer.Serialize(
                typeof(ActorsData),
                data
            )
        );

        ActorRecord belt = Assert.Single(read.Actors);
        Assert.Equal(
            (12, "belt", null, "town", 3, -4, 90),
            (belt.Actor, belt.Type, belt.Site, belt.Level, belt.X, belt.Y, belt.Rotation)
        );
        Assert.Equal(
            data.Actors[0].Components,
            belt.Components
        );
        Assert.Equal(
            (13, "lamp", 180),
            (belt.Parts[0].Actor, belt.Parts[0].Type, belt.Parts[0].Rotation)
        );
        Assert.Equal(
            (21, "apple", 21),
            (belt.Items[0].Actor, belt.Items[0].Type, belt.Stored[0])
        );
    }
}
