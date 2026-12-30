using Core.Actors;
using Core.Actors.Dockable;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Items;
using Xunit;

namespace GoGoTownMods.Tests.SaveDataProps;

/// <summary>
/// Items in and on placed props of mods. In the game each of them is an actor of its own.
/// </summary>
public sealed class ItemsTests
{
    [Fact]
    public void ItemsInACrate_AreThereAgainWithTheirIds()
    {
        using var session = new PropSession();
        Actor crate = session.Place(
            session.Crate,
            3
        );
        int[] items = session.Fill(
            crate.Id,
            2
        );
        FakeTown.Now.Get<ItemModule.Component>(items[1]).Age = 7;

        session.Save();
        session.Reload();

        Assert.Equal(
            items,
            session.ItemsIn(crate.Id)
        );
        Assert.Equal(
            items,
            FakeTown.Now.Actors.m_actors[crate.Id].Children
        );
        Assert.All(
            items,
            id => Assert.Equal(
                (session.Apple, crate.Id),
                (FakeTown.Now.Actors.m_actors[id].ActorType, FakeTown.Now.Actors.m_actors[id].ParentId)
            )
        );
        Assert.Equal(
            2,
            session.StorageOf(crate.Id).m_actorTypeTallies[session.Apple]
        );
        Assert.Equal(
            7,
            FakeTown.Now.Get<ItemModule.Component>(items[1]).Age
        );
        Assert.Empty(session.Log.Errors);
    }

    [Fact]
    public void WhileTheGameSaves_NoneOfThemIsThere_AndAfterwardsEverythingIs()
    {
        using var session = new PropSession();
        Actor bench = session.Place(
            session.Asset<PropActorType>("bench"),
            1
        );
        Actor crate = session.Place(
            session.Crate,
            3
        );
        int[] items = session.Fill(
            crate.Id,
            2
        );

        int[] inTheSave = session.Save();

        Assert.Equal(
            new[] { bench.Id },
            inTheSave
        );
        Assert.Equal(
            items,
            session.ItemsIn(crate.Id)
        );
        Assert.Equal(
            4,
            FakeTown.Now.Actors.m_actors.Count
        );
    }

    [Fact]
    public void AnOverfullCrate_KeepsEveryItem_AndItsLimits()
    {
        using var session = new PropSession();
        Actor crate = session.Place(
            session.Crate,
            3
        );
        int[] items = session.Fill(
            crate.Id,
            5
        );

        session.Save();
        session.Reload();

        ActorItemStorage storage = session.StorageOf(crate.Id);
        Assert.Equal(
            items,
            session.ItemsIn(crate.Id)
        );
        Assert.Equal(
            (3, 2, -2),
            (storage._Area_k__BackingField, storage.m_maxQuantity, storage.m_availableStorage)
        );
    }

    [Fact]
    public void AnEmptyCrate_KeepsItsLimits()
    {
        using var session = new PropSession();
        Actor crate = session.Place(
            session.Crate,
            3
        );

        session.Save();
        session.Reload();

        ActorItemStorage storage = session.StorageOf(crate.Id);
        Assert.Equal(
            (3, 2, 3),
            (storage._Area_k__BackingField, storage.m_maxQuantity, storage.m_availableStorage)
        );
    }

    [Fact]
    public void ItemsInThePartsOfABuilding_StayInTheSamePart()
    {
        using var session = new PropSession();
        Actor building = session.Place(
            session.Building,
            3
        );
        int[] parts = building.Children.ToArray();
        int[] left = session.Fill(
            parts[0],
            1
        );
        int[] right = session.Fill(
            parts[1],
            2
        );

        session.Save();
        session.Reload();

        Assert.Equal(
            parts,
            FakeTown.Now.Actors.m_actors[building.Id].Children
        );
        Assert.Equal(
            left,
            session.ItemsIn(parts[0])
        );
        Assert.Equal(
            right,
            session.ItemsIn(parts[1])
        );
    }

    [Fact]
    public void MaterialsAtAConstructionSite_AreKept()
    {
        using var session = new PropSession();
        Actor site = session.Place(
            session.Asset<ConstructionActorType>("site"),
            3
        );
        FakeTown.Now.Get<ConstructionActorType.Component>(site.Id).Target = session.Crate;
        int[] materials = session.Fill(
            site.Children[0],
            3
        );

        session.Save();
        session.Reload();

        ConstructionActorType.Component loaded = FakeTown.Now.Get<ConstructionActorType.Component>(site.Id);
        Assert.Equal(
            session.Crate,
            loaded.Target
        );
        Assert.Equal(
            materials,
            session.ItemsIn(loaded.StorageActor)
        );
    }

    [Fact]
    public void ADockedItem_StaysWhereItWas()
    {
        using var session = new PropSession();
        Actor shelf = session.Place(
            session.Shelf,
            3
        );
        Actor item = session.Place(
            session.Apple,
            3
        );
        Actor.AddChild(
            shelf.Id,
            item.Id
        );
        FakeTown.Now.Get<DockModule.Component>(shelf.Id).Grid.Places[item.Id] = 2;

        session.Save();
        session.Reload();

        Assert.Equal(
            2,
            FakeTown.Now.Get<DockModule.Component>(shelf.Id).Grid.Places[item.Id]
        );
        Assert.Equal(
            shelf.Id,
            FakeTown.Now.Actors.m_actors[item.Id].ParentId
        );
        Assert.Empty(session.Log.Errors);
    }

    [Fact]
    public void AnItemWhoseIdIsTaken_GetsANewOne_AndTheOthersKeepTheirs()
    {
        using var session = new PropSession();
        Actor crate = session.Place(
            session.Crate,
            3
        );
        int[] items = session.Fill(
            crate.Id,
            3
        );

        session.Save();
        session.Reload(items[1]);

        int[] loaded = session.ItemsIn(crate.Id);
        Assert.Equal(
            (3, items[0], items[2]),
            (loaded.Length, loaded[0], loaded[2])
        );
        Assert.True(loaded[1] > items[2]);
        Assert.Equal(
            session.Asset<AgentActorType>("resident"),
            FakeTown.Now.Actors.m_actors[items[1]].ActorType
        );
        Assert.Equal(
            3,
            session.StorageOf(crate.Id).m_actorTypeTallies[session.Apple]
        );
        Assert.Empty(session.Log.Errors);
    }

    [Fact]
    public void APartWhoseIdIsTaken_GetsANewOne_AndKeepsItsItems()
    {
        using var session = new PropSession();
        Actor building = session.Place(
            session.Building,
            3
        );
        int[] parts = building.Children.ToArray();
        int[] items = session.Fill(
            parts[0],
            2
        );

        session.Save();
        session.Reload(parts[0]);

        int[] loaded = FakeTown.Now.Actors.m_actors[building.Id].Children.ToArray();
        Assert.True(loaded[0] > items[1]);
        Assert.Equal(
            parts[1],
            loaded[1]
        );
        Assert.Equal(
            items,
            session.ItemsIn(loaded[0])
        );
        Assert.Empty(session.ItemsIn(loaded[1]));
    }

    [Fact]
    public void LoadingAndSavingManyTimes_ChangesNothing()
    {
        using var session = new PropSession();
        Actor crate = session.Place(
            session.Crate,
            3
        );
        Actor building = session.Place(
            session.Building,
            5
        );
        int[] items = session.Fill(
            crate.Id,
            4
        );
        int[] more = session.Fill(
            building.Children[1],
            2
        );
        for (int i = 0; i < 3; i++)
        {
            session.Save();
            session.Reload();
        }

        Assert.Equal(
            items,
            session.ItemsIn(crate.Id)
        );
        Assert.Equal(
            more,
            session.ItemsIn(FakeTown.Now.Actors.m_actors[building.Id].Children[1])
        );
        Assert.Equal(
            10,
            FakeTown.Now.Actors.m_actors.Count
        );
    }

    [Fact]
    public void WhenItemsCannotBePutBack_TheCrateIsNotCreatedTwice()
    {
        using var session = new PropSession();
        Actor crate = session.Place(
            session.Crate,
            3
        );
        session.Fill(
            crate.Id,
            2
        );
        session.Save();
        StorageModule.Component.Refuses = true;
        try
        {
            session.Reload();
        }
        finally
        {
            StorageModule.Component.Refuses = false;
        }

        Assert.Single(session.Log.Errors);
        session.Save();
        session.Reload();

        Assert.Single(FakeTown.Now.Actors.m_actorsByType[session.Crate]);
    }

    [Fact]
    public void AStorageWithItems_TellsTheGameThatItChanged()
    {
        using var session = new PropSession();
        Actor crate = session.Place(
            session.Crate,
            3
        );
        session.Fill(
            crate.Id,
            2
        );
        session.Save();
        StorageModule.Component.Commits = 0;

        session.Reload();

        Assert.Equal(
            1,
            StorageModule.Component.Commits
        );
    }
}
