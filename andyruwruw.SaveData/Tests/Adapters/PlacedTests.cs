using System;
using System.Collections.Generic;
using System.Linq;
using Core.Achievements;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Common;
using Core.Triggers;
using GoGoTownMods.SaveData;
using Xunit;

namespace GoGoTownMods.Tests.SaveDataProps;

/// <summary>
/// What players do to placed props of mods, and what else can happen to them around a save.
/// </summary>
public sealed class PlacedTests
{
    /// <summary>Docks a new vase, with its place as its look too.</summary>
    private static int Decorate(
        PropSession session,
        Actor shelf,
        int place,
        int rotation
    )
    {
        Actor vase = session.Place(
            session.Asset<DockableActorType>("vase"),
            0
        );
        vase.Look = place;
        Assert.True(DockModule.Component.TryDockItem(
            vase.Id,
            rotation,
            -1,
            shelf.Id,
            place
        ));
        return vase.Id;
    }

    [Fact]
    public void APropInAShop_StaysOutOfTheSave()
    {
        using var session = new PropSession();
        Actor shop = session.Place(
            session.Asset<PropActorType>("bench"),
            1
        );
        Actor trap = session.Place(
            session.Asset<PropActorType>("bench"),
            2
        );
        var zone = new TriggerZoneModule.Component();
        FakeTown.Now.Add(
            trap,
            zone
        );
        Actor crate = session.Place(
            session.Crate,
            3
        );
        crate.m_zones.Add(shop.Id);
        crate.m_zones.Add(trap.Id);
        zone.CurrentTriggers.Add(crate.Id);

        int[] inTheSave = session.Save();

        Assert.Equal(
            new[] { shop.Id, trap.Id },
            inTheSave
        );
        Assert.Contains(
            crate.Id,
            zone.CurrentTriggers
        );
        Assert.Empty(session.Log.Errors);
    }

    [Fact]
    public void AchievementCountsOfProps_StayOutOfTheSave_AndAreBackAfterIt()
    {
        using var session = new PropSession();
        PropActorType bench = session.Asset<PropActorType>("bench");
        var painted = new Il2CppSystem.Collections.Generic.Dictionary<ScriptableObjectWithGUID, int>
        {
            [bench] = 2,
            [session.Crate] = 3,
        };
        FakeTown.Now.Stats.m_actorTypeStats[AchievementStatUnlock.ECode.PAINT_OBJECT] = painted;

        session.Save();

        Assert.Equal(
            new Dictionary<string, int> { ["bench"] = 2 },
            session.SavedCounts
        );
        Assert.Equal(
            2,
            painted[bench]
        );
        Assert.Equal(
            3,
            painted[session.Crate]
        );
        Assert.Empty(session.Log.Errors);
    }

    [Fact]
    public void AModThatFailsAfterItsPropWasCreated_DoesNotDoubleIt()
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
        session.Save();
        session.Started = () => session.Props.Modded.Find($"{PropSession.ModId}/crate").ActorIdChanged += (
            _,
            _
        ) => throw new InvalidOperationException("mod bug");

        session.Reload(crate.Id);
        session.Save();
        session.Started = null;
        session.Reload();

        int loaded = Assert.Single(FakeTown.Now.Actors.m_actorsByType[session.Crate]);
        Assert.Equal(
            items,
            session.ItemsIn(loaded)
        );
    }

    [Fact]
    public void Paint_IsKept()
    {
        using var session = new PropSession();
        Actor crate = session.Place(
            session.Crate,
            3
        );
        FakeTown.Now.Add(
            crate,
            new CustomisationComponent { Colour = 5 }
        );

        for (int i = 0; i < 2; i++)
        {
            session.Save();
            session.Reload();
        }

        Assert.Equal(
            5,
            FakeTown.Now.Get<CustomisationComponent>(crate.Id).Colour
        );
        Assert.Empty(session.Log.Errors);
    }

    [Fact]
    public void AnAddedComponentTheGameRefuses_IsLeftOut_AndLogged()
    {
        using var session = new PropSession();
        Actor crate = session.Place(
            session.Crate,
            3
        );
        FakeTown.Now.Add(
            crate,
            new CustomisationComponent { Colour = -1 }
        );

        session.Save();
        session.Reload();

        Assert.Null(FakeTown.Now.Get<CustomisationComponent>(crate.Id));
        Assert.DoesNotContain(
            FakeTown.Now.Actors.m_actors[crate.Id].ComponentTypes,
            type => type.System == typeof(CustomisationComponent)
        );
        Assert.Contains(
            "CustomisationComponent could not be restored",
            Assert.Single(session.Log.Errors)
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DecorOnAShelf_IsBackInItsPlace(bool isIdTaken)
    {
        using var session = new PropSession();
        Actor shelf = session.Place(
            session.Shelf,
            3
        );
        int first = Decorate(
            session,
            shelf,
            4,
            90
        );
        int second = Decorate(
            session,
            shelf,
            6,
            180
        );
        FakeTown.Now.Add(
            FakeTown.Now.Actors.m_actors[second],
            new CustomisationComponent { Colour = 8 }
        );

        Assert.Empty(session.Save());
        session.Reload(isIdTaken ? new[] { second } : Array.Empty<int>());

        int[] decor = FakeTown.Now.Actors.m_actors[shelf.Id].Children.ToArray();
        Assert.Equal(
            2,
            decor.Length
        );
        Assert.Equal(
            first,
            decor[0]
        );
        Assert.Equal(
            isIdTaken,
            decor[1] != second
        );
        Assert.Equal(
            new[] { (decor[0], 4), (decor[1], 6) },
            FakeTown.Now.Get<DockModule.Component>(shelf.Id).Grid.Places.Select(place => (place.Key, place.Value)).OrderBy(place => place.Value)
        );
        Assert.Equal(
            new[] { (90, 4), (180, 6) },
            decor.Select(id => (FakeTown.Now.Get<FootprintModule.Component>(id).LocalRotation, FakeTown.Now.Actors.m_actors[id].Look))
        );
        Assert.Equal(
            8,
            FakeTown.Now.Get<CustomisationComponent>(decor[1]).Colour
        );
        Assert.Empty(session.Log.Errors);
        Assert.Empty(session.Log.Warnings);
    }

    [Fact]
    public void APartThatANewVersionDropped_IsNotCreatedAgain_AndIsLogged()
    {
        using var session = new PropSession();
        Actor building = session.Place(
            session.Building,
            3
        );
        int[] items = session.Fill(
            building.Children[0],
            1
        );
        session.Save();
        session.BuildingParts = new[] { "corner" };

        session.Reload();

        int part = Assert.Single(FakeTown.Now.Actors.m_actors[building.Id].Children);
        Assert.Equal(
            items,
            session.ItemsIn(part)
        );
        Assert.Contains(
            "no longer has a part of type guid-corner",
            Assert.Single(session.Log.Warnings)
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void APropDeletedRightBeforeASave_IsNotInTheSave_AndDoesNotComeBack(bool isSite)
    {
        using var session = new PropSession();
        Actor deleted = session.Place(
            isSite ? session.Asset<ConstructionActorType>("site") : session.Crate,
            3
        );
        if (isSite)
        {
            FakeTown.Now.Get<ConstructionActorType.Component>(deleted.Id).Target = session.Crate;
        }

        FakeTown.Now.Actors.DestroyActor(deleted.Id);

        Assert.Empty(session.Save());
        session.Reload();

        Assert.Empty(FakeTown.Now.Actors.m_actors);
    }

    [Fact]
    public void ALimit_NeedsATown_AndIsNeverNegative()
    {
        using var session = new PropSession();
        ModdedProp crate = session.Props.Modded.Find($"{PropSession.ModId}/crate");

        Assert.Throws<ArgumentOutOfRangeException>(() => crate.UnlockUpTo(-1));
        Assert.Throws<InvalidOperationException>(() => crate.UnlockUpTo(4));
    }
}
