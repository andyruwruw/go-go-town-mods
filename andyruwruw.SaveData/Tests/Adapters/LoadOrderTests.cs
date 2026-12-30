using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules.Interaction;
using GoGoTownMods.SaveData;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace GoGoTownMods.Tests.SaveDataProps;

/// <summary>
/// When mods hear about a town compared to when its props of mods are created.
/// </summary>
public sealed class LoadOrderTests
{
    private static SaveDataEntry<List<int>> Open(
        PropSession session,
        string modId
    )
    {
        return session.Entries.Open<List<int>>(
            modId,
            null,
            null
        );
    }

    [Fact]
    public void AModWithoutProps_FindsThePropsOfOthersInLoaded()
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
        int[] found = null;
        session.Started = () => Open(
            session,
            "storage.mod"
        ).Loaded += _ => found = StorageModule.Components.Has(crate.Id) ? session.ItemsIn(crate.Id) : null;

        session.Reload();

        Assert.Equal(
            items,
            found
        );
    }

    [Fact]
    public void TheModThatAddsAProp_GetsLoadedFirst()
    {
        using var session = new PropSession();
        Actor crate = session.Place(
            session.Crate,
            3
        );
        session.Save();
        var calls = new List<string>();
        session.Started = () =>
        {
            Open(
                session,
                "storage.mod"
            ).Loaded += _ => calls.Add("other mod");
            Open(
                session,
                PropSession.ModId
            ).Loaded += _ =>
            {
                calls.Add("owner");
                FakeTown.Now.Actors.OnActorCreated += actor => calls.Add($"created {actor.Id}");
            };
        };

        session.Reload();

        Assert.Equal(
            new[] { "owner", $"created {crate.Id}", "other mod" },
            calls
        );
    }

    [Fact]
    public void PropsOnALevelThatIsNotLoadedYet_ComeLater_AndStayStoredUntilThen()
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
        session.Started = () => FakeTown.Now.IsLevelLoaded = false;
        session.Reload();
        Assert.False(FakeTown.Now.Actors.HasActor(crate.Id));

        session.Save();
        session.Started = null;
        session.Reload();

        Assert.Equal(
            items,
            session.ItemsIn(crate.Id)
        );
    }

    [Fact]
    public void NewActors_NeverTakeAnIdThatIsStillStored()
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
        session.Started = () => FakeTown.Now.IsLevelLoaded = false;
        session.Reload();

        Actor resident = session.Place(
            session.Asset<Core.Actors.Types.AgentActorType>("resident"),
            1
        );
        FakeTown.Now.IsLevelLoaded = true;
        session.Frame();

        Assert.True(resident.Id > items[1]);
        Assert.Equal(
            items,
            session.ItemsIn(crate.Id)
        );
    }

    [Fact]
    public void InSavingAndSaved_EveryModFindsAllProps()
    {
        using var session = new PropSession();
        Actor crate = session.Place(
            session.Crate,
            3
        );
        var seen = new List<string>();
        foreach (string modId in new[] { "storage.mod", PropSession.ModId })
        {
            SaveDataEntry<List<int>> entry = Open(
                session,
                modId
            );
            entry.Saving += _ => seen.Add($"{modId} saving {StorageModule.Components.Has(crate.Id)}");
            entry.Saved += () => seen.Add($"{modId} saved {StorageModule.Components.Has(crate.Id)}");
        }

        int[] inTheSave = session.Save();

        Assert.Empty(inTheSave);
        Assert.Equal(
            new[]
            {
                "storage.mod saving True", $"{PropSession.ModId} saving True",
                $"{PropSession.ModId} saved True", "storage.mod saved True",
            },
            seen
        );
    }
}
