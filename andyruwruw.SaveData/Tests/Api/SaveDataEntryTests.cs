using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using GoGoTownMods.SaveData;
using Xunit;

namespace GoGoTownMods.Tests.SaveData.Api;

public class SaveDataEntryTests
{
    private const string Mod = "test.mod";

    private readonly FakeEntryHost _host = new();
    private readonly EntryRegistry _registry;

    public SaveDataEntryTests()
    {
        _registry = new EntryRegistry(_host);
    }

    [Fact]
    public void Value_IsDefaultBeforeAnyWorld()
    {
        SaveDataEntry<FarmData> entry = OpenFarm();

        Assert.NotNull(entry.Value);
        Assert.Equal(
            "farm",
            entry.Value.Name
        );
        Assert.Null(entry.World);
        Assert.False(entry.HasSavedData);
    }

    [Fact]
    public void SaveThenLoad_RoundTripsTheValue()
    {
        SaveDataEntry<FarmData> entry = OpenFarm();
        entry.Value.Count = 7;
        entry.Value.Season = Season.Summer;
        entry.Value.Plots.Add(3);
        entry.Value.Stock["wood"] = 12;
        string data = Save();

        entry.Value = new FarmData();
        Load(data);

        Assert.True(entry.HasSavedData);
        Assert.Equal(
            WorldLoadKind.SaveFile,
            entry.World
        );
        Assert.Equal(
            7,
            entry.Value.Count
        );
        Assert.Equal(
            Season.Summer,
            entry.Value.Season
        );
        Assert.Equal(
            new[] { 3 },
            entry.Value.Plots
        );
        Assert.Equal(
            12,
            entry.Value.Stock["wood"]
        );
        Assert.Null(entry.LastError);
    }

    [Fact]
    public void Save_WrapsTheValueWithItsVersion()
    {
        OpenFarm(new SaveDataOptions<FarmData> { Version = 3 });

        string data = Save();

        JsonNode root = JsonNode.Parse(data);
        Assert.Equal(
            1,
            (int)root["SaveDataEntry"]
        );
        Assert.Equal(
            3,
            (int)root["Version"]
        );
        Assert.Equal(
            "farm",
            (string)root["Value"]["Name"]
        );
    }

    [Fact]
    public void Load_WithoutDataStartsFromDefault()
    {
        SaveDataEntry<FarmData> entry = OpenFarm();
        entry.Value.Count = 5;

        Load(
            null,
            WorldLoadKind.NewGame
        );

        Assert.Equal(
            0,
            entry.Value.Count
        );
        Assert.False(entry.HasSavedData);
        Assert.Equal(
            WorldLoadKind.NewGame,
            entry.World
        );
    }

    [Fact]
    public void Saving_CanReplaceTheValueBeforeItIsStored()
    {
        SaveDataEntry<FarmData> entry = OpenFarm();
        int savedCalls = 0;
        entry.Saving += previous => entry.Value = new FarmData { Count = 42 };
        entry.Saved += () => savedCalls++;

        string data = Save();
        entry.Value = new FarmData();
        Load(data);

        Assert.Equal(
            42,
            entry.Value.Count
        );
        Assert.Equal(
            1,
            savedCalls
        );
    }

    [Fact]
    public void Loaded_FiresOnLoadAndReplaysForLateSubscribers()
    {
        SaveDataEntry<FarmData> entry = OpenFarm();
        var early = new List<int>();
        entry.Loaded += value => early.Add(value.Count);
        entry.Value.Count = 2;
        Load(Save());

        var late = new List<int>();
        entry.Loaded += value => late.Add(value.Count);

        Assert.Equal(
            new[] { 2 },
            early
        );
        Assert.Equal(
            new[] { 2 },
            late
        );
    }

    [Fact]
    public void Loaded_DoesNotReplayBeforeAnyWorld()
    {
        SaveDataEntry<FarmData> entry = OpenFarm();
        int calls = 0;

        entry.Loaded += value => calls++;

        Assert.Equal(
            0,
            calls
        );
    }

    [Fact]
    public void FailingHandler_DoesNotStopOthersOrTheSave()
    {
        SaveDataEntry<FarmData> entry = OpenFarm();
        bool secondRan = false;
        entry.Saving += value => throw new InvalidOperationException("boom");
        entry.Saving += value => secondRan = true;

        string data = Save();

        Assert.True(secondRan);
        Assert.NotNull(data);
        Assert.Contains(
            _host.FakeLog.Errors,
            e => e.Contains("Saving handler failed")
        );
    }

    [Fact]
    public void LegacyRawJson_ReadsAsVersionZeroAndCanBeUpgraded()
    {
        int seenVersion = -1;
        var options = new SaveDataOptions<FarmData>
        {
            Version = 2,
            Upgrade = (version, node) =>
            {
                seenVersion = version;
                return new JsonObject { ["Count"] = (int)node["count"] * 10 };
            },
        };
        SaveDataEntry<FarmData> entry = OpenFarm(options);

        Load("{\"count\":4}");

        Assert.Equal(
            0,
            seenVersion
        );
        Assert.Equal(
            40,
            entry.Value.Count
        );
        Assert.True(entry.HasSavedData);
    }

    [Fact]
    public void LegacyRawJson_WithoutUpgradeReadsDirectly()
    {
        SaveDataEntry<List<int>> entry = _registry.Open<List<int>>(
            Mod,
            null,
            null
        );

        Load("[4,5]");

        Assert.Equal(
            new[] { 4, 5 },
            entry.Value
        );
    }

    [Fact]
    public void Upgrade_IsNotCalledForCurrentVersion()
    {
        bool called = false;
        SaveDataEntry<FarmData> entry = OpenFarm(new SaveDataOptions<FarmData>
        {
            Upgrade = (version, node) =>
            {
                called = true;
                return node;
            },
        });
        entry.Value.Count = 9;
        string data = Save();

        Load(data);

        Assert.False(called);
        Assert.Equal(
            9,
            entry.Value.Count
        );
    }

    [Fact]
    public void NewerVersion_IsReadAndAKeptCopyIsMade()
    {
        SaveDataEntry<FarmData> entry = OpenFarm();

        Load("{\"SaveDataEntry\":1,\"Version\":5,\"Value\":{\"Count\":3,\"NewThing\":true}}");

        Assert.Equal(
            3,
            entry.Value.Count
        );
        Assert.Single(_host.Kept);
        Assert.Contains(
            _host.FakeLog.Warnings,
            w => w.Contains("newer version")
        );
    }

    [Theory]
    [InlineData("not json at all")]
    [InlineData("{\"SaveDataEntry\":1,\"Version\":1,\"Value\":{\"Count\":\"many\"}}")]
    [InlineData("[1,2,3]")]
    public void UnreadableData_StartsFromDefaultAndKeepsTheOriginal(string data)
    {
        SaveDataEntry<FarmData> entry = OpenFarm();

        Load(data);

        Assert.Equal(
            0,
            entry.Value.Count
        );
        Assert.False(entry.HasSavedData);
        Assert.NotNull(entry.LastError);
        Assert.Equal(
            data,
            Assert.Single(_host.Kept).Value
        );
        Assert.Single(_host.FakeLog.Errors);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{\"SaveDataEntry\":1,\"Version\":1,\"Value\":{\"Plots\":\"wrong\"}}")]
    [InlineData("{\"SaveDataEntry\":1,\"Version\":7,\"Value\":{\"Count\":3}}")]
    public void DataThatCanNotBeCopiedAway_StaysInTheSave(string data)
    {
        SaveDataEntry<FarmData> entry = OpenFarm();
        _host.CanKeep = false;

        Load(data);
        entry.Value.Name = "changed";

        Assert.Equal(
            data,
            Save()
        );
    }

    [Fact]
    public void AFailingLoadedHandler_AfterUnreadableData_KeepsThatData()
    {
        OpenFarm().Loaded += _ => throw new InvalidOperationException("no default either");

        Load("not json");

        Assert.Equal(
            "not json",
            Save()
        );
    }

    [Fact]
    public void JsonNull_LoadsTheDefault()
    {
        SaveDataEntry<FarmData> entry = OpenFarm();

        Load("{\"SaveDataEntry\":1,\"Version\":1,\"Value\":null}");

        Assert.NotNull(entry.Value);
        Assert.Equal(
            "farm",
            entry.Value.Name
        );
    }

    [Fact]
    public void SettingNullOrReset_GivesTheDefault()
    {
        SaveDataEntry<FarmData> entry = OpenFarm(new SaveDataOptions<FarmData> { CreateDefault = () => new FarmData { Count = 1 } });
        entry.Value.Count = 8;

        entry.Value = null;
        Assert.Equal(
            1,
            entry.Value.Count
        );

        entry.Value.Count = 8;
        entry.Reset();
        Assert.Equal(
            1,
            entry.Value.Count
        );
    }

    [Fact]
    public void InterfaceEntry_RoundTrips()
    {
        SaveDataEntry<ITownNotes> entry = _registry.Open<ITownNotes>(
            Mod,
            "notes",
            null
        );
        entry.Value.Title = "Beebs";
        entry.Value.Visits = 3;
        entry.Value.Lines.Add("hello");
        string data = Save("test.mod/notes");

        Load(
            data,
            id: "test.mod/notes"
        );

        Assert.Equal(
            "Beebs",
            entry.Value.Title
        );
        Assert.Equal(
            3,
            entry.Value.Visits
        );
        Assert.Equal(
            new[] { "hello" },
            entry.Value.Lines
        );
    }

    [Fact]
    public void PrimitiveAndCollectionRoots_Work()
    {
        SaveDataEntry<int> counter = _registry.Open<int>(
            Mod,
            "counter",
            null
        );
        SaveDataEntry<string> name = _registry.Open<string>(
            Mod,
            "name",
            null
        );
        SaveDataEntry<Dictionary<int, List<string>>> map = _registry.Open<Dictionary<int, List<string>>>(
            Mod,
            "map",
            null
        );
        counter.Value = 12;
        map.Value[4] = new List<string> { "a" };

        Assert.Equal(
            string.Empty,
            name.Value
        );
        string counterData = Save("test.mod/counter");
        string mapData = Save("test.mod/map");
        counter.Value = 0;
        map.Value.Clear();
        Load(
            counterData,
            id: "test.mod/counter"
        );
        Load(
            mapData,
            id: "test.mod/map"
        );

        Assert.Equal(
            12,
            counter.Value
        );
        Assert.Equal(
            "a",
            map.Value[4][0]
        );
    }

    [Fact]
    public void SerializeFailure_KeepsTheLastStoredData()
    {
        SaveDataEntry<List<object>> entry = _registry.Open<List<object>>(
            Mod,
            "objects",
            null
        );
        entry.Value = new List<object> { 1, "two" };
        string first = Save("test.mod/objects");
        Assert.NotNull(first);

        entry.Value = new List<object> { new Unsaveable { Broken = () => 1 } };
        string second = Save("test.mod/objects");

        Assert.Equal(
            first,
            second
        );
        Assert.NotNull(entry.LastError);
    }

    [Fact]
    public void AMemberAddedToTheClass_GetsItsDefault_WithoutAnUpgrade()
    {
        SaveDataEntry<FarmData> entry = OpenFarm();

        Load("{\"SaveDataEntry\":1,\"Version\":1,\"Value\":{\"Count\":4}}");

        Assert.Equal(
            4,
            entry.Value.Count
        );
        Assert.Equal(
            "farm",
            entry.Value.Name
        );
        Assert.NotNull(entry.Value.Stock);
        Assert.Null(entry.LastError);
    }

    [Fact]
    public void LoadFailed_ComesBeforeLoaded_AndMayStillChangeTheValue()
    {
        SaveDataEntry<FarmData> entry = OpenFarm();
        var calls = new List<string>();
        entry.LoadFailed += error =>
        {
            calls.Add(error.Problem.ToString());
            entry.Value.Count = 99;
        };
        entry.Loaded += farm => calls.Add($"loaded {farm.Count}");

        Load("not json at all");

        Assert.Equal(
            new[] { "DataUnreadable", "loaded 99" },
            calls
        );
    }

    [Fact]
    public void LoadFailed_TellsAboutAFailingHandler()
    {
        SaveDataEntry<FarmData> entry = OpenFarm();
        var errors = new List<SaveDataError>();
        entry.LoadFailed += errors.Add;
        var broken = new InvalidOperationException("boom");
        entry.Loaded += _ => throw broken;

        Load(null);

        SaveDataError error = Assert.Single(errors);
        Assert.Equal(
            SaveDataProblem.HandlerFailed,
            error.Problem
        );
        Assert.Same(
            broken,
            error.Exception
        );
        Assert.Same(
            error,
            entry.LastError
        );
    }

    [Fact]
    public void LoadFailed_TellsAboutATownWhoseFileCantBeRead()
    {
        SaveDataEntry<FarmData> entry = OpenFarm();
        SaveDataError seen = null;
        entry.LoadFailed += error => seen = error;
        var cause = new SaveDataError(
            SaveDataProblem.FileUnreadable,
            "damaged"
        );

        _host.Entry(Mod).TakeIn(
            null,
            WorldLoadKind.SaveFile,
            cause
        );
        _host.Entry(Mod).RaiseLoaded();

        Assert.Same(
            cause,
            seen
        );
    }

    [Fact]
    public void SaveFailed_ComesOnceTheChangesAreBack_BeforeSaved()
    {
        SaveDataEntry<FarmData> entry = OpenFarm();
        bool isIn = true;
        var calls = new List<string>();
        entry.Saving += _ => entry.HoldOut.TakeOut(
            () => isIn = false,
            () => isIn = true
        );
        entry.Saving += _ => throw new InvalidOperationException("boom");
        entry.SaveFailed += error => calls.Add($"{error.Problem} {isIn}");
        entry.SaveFailed += _ => throw new InvalidOperationException("also broken");
        entry.Saved += () => calls.Add("saved");

        Save();

        Assert.Equal(
            new[] { "HandlerFailed True", "saved" },
            calls
        );
    }

    [Fact]
    public void SaveFailed_TellsAboutChangesThatStayedInOrOut()
    {
        SaveDataEntry<FarmData> entry = OpenFarm();
        var errors = new List<SaveDataError>();
        entry.SaveFailed += errors.Add;
        entry.Saving += _ => entry.HoldOut.TryTakeOutTogether(
            "the extra plots",
            () => throw new InvalidOperationException("no")
        );
        entry.Saving += _ => entry.HoldOut.TakeOut(
            () => { },
            () => throw new InvalidOperationException("no")
        );

        Save();

        Assert.Equal(
            2,
            errors.Count
        );
        Assert.All(
            errors,
            error => Assert.Equal(
                SaveDataProblem.HoldOutFailed,
                error.Problem
            )
        );
        Assert.Contains(
            "the extra plots",
            errors[0].Message
        );
    }

    [Fact]
    public void SaveFailed_TellsAboutAValueThatCantBeStored_AndTheNextGoodSaveClearsTheError()
    {
        SaveDataEntry<List<object>> entry = _registry.Open<List<object>>(
            Mod,
            "objects",
            null
        );
        var errors = new List<SaveDataProblem>();
        entry.SaveFailed += error => errors.Add(error.Problem);
        entry.Value = new List<object> { new Unsaveable { Broken = () => 1 } };
        Save("test.mod/objects");
        Assert.NotNull(entry.LastError);

        entry.Value = new List<object> { 1 };
        Save("test.mod/objects");

        Assert.Equal(
            SaveDataProblem.NotSerializable,
            Assert.Single(errors)
        );
        Assert.Null(entry.LastError);
    }

    private SaveDataEntry<FarmData> OpenFarm(SaveDataOptions<FarmData> options = null)
    {
        return _registry.Open(
            Mod,
            null,
            options
        );
    }

    private string Save(string id = Mod)
    {
        IOpenEntry entry = _host.Entry(id);
        entry.HoldOut.Begin(
            _host.Log,
            id
        );
        string data = entry.BeginSave();
        entry.HoldOut.End();
        entry.EndSave();
        return data;
    }

    private void Load(
        string data,
        WorldLoadKind kind = WorldLoadKind.SaveFile,
        string id = Mod
    )
    {
        _host.Entry(id).TakeIn(
            data,
            kind,
            null
        );
        _host.Entry(id).RaiseLoaded();
    }

    public enum Season
    {
        Spring,
        Summer,
    }

    public interface ITownNotes
    {
        public string Title { get; set; }

        public int Visits { get; set; }

        public List<string> Lines { get; }
    }

    public sealed class FarmData
    {
        public string Name { get; set; } = "farm";

        public int Count { get; set; }

        public Season Season { get; set; }

        public List<int> Plots { get; set; } = new();

        public Dictionary<string, int> Stock { get; set; } = new();
    }

    public sealed class Unsaveable
    {
        public Func<int> Broken { get; set; }
    }
}
