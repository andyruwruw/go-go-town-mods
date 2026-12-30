using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using System.Text;
using System.Text.Json.Nodes;
using GoGoTownMods.SaveData;
using GoGoTownMods.SaveData.Core;
using GoGoTownMods.SaveData.Core.Props;
using GoGoTownMods.Tests.SaveData.Api;
using Xunit;

namespace GoGoTownMods.Tests.SaveData;

/// <summary>
/// Plays whole sessions (load, save, reload) against real files, the way the game's hooks drive the lifecycle.
/// </summary>
public sealed class SaveLifecycleTests : IDisposable
{
    private const string FileName = "DWC_Save_0.sav";

    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        "ggt-lifecycle-" + Guid.NewGuid().ToString("N")
    );

    private readonly SaveDataSettings _settings = new();
    private readonly List<string> _calls = new();
    private readonly Dictionary<string, string> _versions = new();
    private FakeLog _log = new();
    private int _date;

    public SaveLifecycleTests()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
    }

    /// <summary>Makes reading a file fail the way a sync client or virus scanner holding it does.</summary>
    private static IDisposable Lock(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            return new FileStream(
                path,
                FileMode.Open,
                FileAccess.ReadWrite,
                FileShare.None
            );
        }

        UnixFileMode before = File.GetUnixFileMode(path);
        File.SetUnixFileMode(
            path,
            UnixFileMode.None
        );
        return new Unlock(
            path,
            before
        );
    }

    private static SaveDataEntry<List<string>> Open(
        EntryRegistry entries,
        string id,
        string key = null
    )
    {
        return entries.Open<List<string>>(
            id,
            key,
            null
        );
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(
                _root,
                true
            );
        }
    }

    [Fact]
    public void StoredData_ComesBack()
    {
        Save(StartNewTown(Mod(
            "a",
            "one"
        )));

        Assert.Equal(
            "one",
            LoadedBy("a")
        );
    }

    [Fact]
    public void WorldChanging_IsRaisedBeforeEveryNewWorld_AndAFailureThereCostsNoData()
    {
        Save(StartNewTown(Mod(
            "a",
            "one"
        )));
        FakeMod mod = Mod("a");
        SaveLifecycle lifecycle = Start(mod);
        var loadedWhenRaised = new List<string>();
        lifecycle.WorldChanging += () => loadedWhenRaised.Add(mod.Loaded);
        lifecycle.WorldChanging += () => throw new InvalidOperationException("broken");

        Load(lifecycle);
        lifecycle.StartWithoutSave(WorldLoadKind.NewGame);

        Assert.Equal(
            new[] { null, "one" },
            loadedWhenRaised
        );
        Assert.Equal(
            2,
            _log.Errors.Count
        );
    }

    [Fact]
    public void Actors_AreStoredUnderTheirMod_AndSurviveASaveWithoutIt()
    {
        Save(StartNewTown(
            Mod(
                "a/actors",
                "[statue]"
            ),
            Mod(
                "b",
                "two"
            )
        ));
        SaveLifecycle withoutA = Start(Mod("b"));
        Load(withoutA);
        Save(withoutA);

        Assert.Equal(
            "[statue]",
            LoadedBy("a/actors")
        );
    }

    [Fact]
    public void EverySave_WritesExactlyOneFile()
    {
        SaveLifecycle lifecycle = StartNewTown(
            Mod(
                "a",
                "one"
            ),
            Mod(
                "a/more",
                "two"
            ),
            Mod(
                "b",
                "three"
            )
        );
        Save(lifecycle);
        Save(lifecycle);
        Save(lifecycle);

        string[] files = Directory.GetFiles(
            _root,
            "*",
            SearchOption.AllDirectories
        ).Where(file => file != SavePath).ToArray();
        Assert.Equal(
            CompanionPath,
            Assert.Single(files)
        );
    }

    [Fact]
    public void File_NamesOurVersion_AndEachModsIdVersionAndData()
    {
        Save(StartNewTown(
            Mod(
                "a",
                "one"
            ),
            Mod(
                "b",
                "two"
            )
        ));

        _versions["a"] = "2.0.0";
        SaveLifecycle withoutB = Start(Mod(
            "a",
            "newer"
        ));
        _versions.Remove("b");
        Load(withoutB);
        Save(withoutB);

        JsonNode root = JsonNode.Parse(File.ReadAllBytes(CompanionPath));
        JsonNode mods = root["Records"][0]["Mods"];
        Assert.Equal(
            "9.8.7",
            (string)root["SaveDataVersion"]
        );
        Assert.Equal(
            "[{\"ModId\":\"a\",\"ModVersion\":\"2.0.0\",\"Data\":{\"\":\"newer\"}},{\"ModId\":\"b\",\"ModVersion\":\"1.0.0\",\"Data\":{\"\":\"two\"}}]",
            mods.ToJsonString()
        );
        Assert.Contains(
            _log.Warnings,
            warning => warning.Contains("not loaded: b 1.0.0")
        );
    }

    [Fact]
    public void IdThatIsNoLoadedPlugin_IsStillStored_WithAWarning()
    {
        FakeMod mod = Mod(
            "a",
            "one"
        );
        _versions.Clear();
        Save(StartNewTown(mod));

        Assert.Contains(
            "not the GUID of a loaded plugin",
            Assert.Single(_log.Warnings)
        );
        Assert.Equal(
            "one",
            LoadedBy("a")
        );
        Assert.Null(CompanionStore.Read(CompanionPath).Records[0].Entries["a"].ModVersion);
    }

    [Fact]
    public void MissingMod_KeepsItsData_ThroughManySaves()
    {
        Save(StartNewTown(
            Mod(
                "a",
                "one"
            ),
            Mod(
                "b",
                "two"
            )
        ));

        SaveLifecycle withoutB = Start(Mod(
            "a",
            "newer"
        ));
        Load(withoutB);
        Save(withoutB);
        Save(withoutB);
        Save(withoutB);

        Assert.Contains(
            _log.Warnings,
            warning => warning.Contains("not loaded: b")
        );
        Assert.Equal(
            "two",
            LoadedBy("b")
        );
        Assert.Equal(
            "newer",
            LoadedBy("a")
        );
    }

    [Fact]
    public void AllModsMissing_KeepsTheirData()
    {
        Save(StartNewTown(Mod(
            "a",
            "one"
        )));

        SaveLifecycle noMods = Start();
        Load(noMods);
        Save(noMods);
        Save(noMods);

        Assert.Equal(
            "one",
            LoadedBy("a")
        );
    }

    [Fact]
    public void MissingKeyOfALoadedMod_IsKept_WithoutAWarning()
    {
        Save(StartNewTown(
            Mod(
                "a",
                "one"
            ),
            Mod(
                "a/visits",
                "42"
            )
        ));

        SaveLifecycle lifecycle = Start(Mod(
            "a",
            "one"
        ));
        Load(lifecycle);
        Save(lifecycle);

        Assert.DoesNotContain(
            _log.Warnings,
            warning => warning.Contains("not loaded")
        );
        Assert.Equal(
            "42",
            LoadedBy("a/visits")
        );
    }

    [Fact]
    public void NewTown_DoesNotInheritDataFromThePreviousTown()
    {
        Save(StartNewTown(
            Mod(
                "a",
                "one"
            ),
            Mod(
                "b",
                "two"
            )
        ));
        SaveLifecycle lifecycle = Start(Mod(
            "a",
            "newer"
        ));
        Load(lifecycle);

        lifecycle.StartWithoutSave(WorldLoadKind.NewGame);
        lifecycle.Tick(
            true,
            0
        );
        Save(lifecycle);

        Assert.Null(LoadedBy("b"));
    }

    [Fact]
    public void AnotherPlayersTown_IsNeverStored_ButModsStillTakeTheirChangesOut()
    {
        FakeMod mod = Mod(
            "a",
            "one"
        );
        SaveLifecycle lifecycle = Start(mod);
        lifecycle.StartWithoutSave(WorldLoadKind.MultiplayerJoin);
        lifecycle.Tick(
            true,
            0
        );
        Assert.False(lifecycle.IsStoring);
        _calls.Clear();

        Save(lifecycle);

        Assert.NotEmpty(_calls);
        Assert.Empty(mod.NotWritten);
        Assert.False(File.Exists(CompanionPath) || File.Exists(BackupPath));
    }

    [Fact]
    public void ClosedMod_IsDroppedFromTheNextSave()
    {
        FakeMod mod = Mod(
            "a",
            "one"
        );
        Save(StartNewTown(
            mod,
            Mod(
                "b",
                "two"
            )
        ));
        SaveLifecycle lifecycle = Start(
            mod,
            Mod(
                "b",
                "two"
            )
        );
        Load(lifecycle);

        lifecycle.Unregister(mod);
        Save(lifecycle);

        Assert.Null(LoadedBy("a"));
    }

    [Fact]
    public void ReopenedMod_GetsWhatWasStoredLast()
    {
        FakeMod mod = Mod(
            "a",
            "one"
        );
        SaveLifecycle lifecycle = StartNewTown(mod);
        mod.Data = "two";
        Save(lifecycle);

        lifecycle.Unregister(mod);
        lifecycle.Register(mod);

        Assert.Equal(
            "two",
            mod.Loaded
        );
        Save(lifecycle);
        Assert.Equal(
            "two",
            LoadedBy("a")
        );
    }

    [Fact]
    public void ModWithNothingToStoreAnymore_RemovesItsData()
    {
        FakeMod mod = Mod(
            "a",
            "one"
        );
        SaveLifecycle lifecycle = StartNewTown(mod);
        Save(lifecycle);

        mod.Data = null;
        Save(lifecycle);
        Save(lifecycle);

        Assert.False(File.Exists(CompanionPath));
        Assert.False(File.Exists(BackupPath));
    }

    [Fact]
    public void NothingToStore_ButGameWriteFails_OldSaveStillFindsItsData()
    {
        FakeMod mod = Mod(
            "a",
            "one"
        );
        SaveLifecycle lifecycle = StartNewTown(mod);
        Save(lifecycle);

        mod.Data = null;
        Save(
            lifecycle,
            gameWritesFile: false
        );

        Assert.Equal(
            "one",
            LoadedBy("a")
        );
    }

    [Fact]
    public void OpeningAnotherModDuringASave_StoresItToo_AndPutsEveryoneBack()
    {
        SaveLifecycle lifecycle = null;
        FakeMod late = Mod(
            "late",
            "opened while saving"
        );
        FakeMod first = Mod(
            "first",
            "x"
        );
        FakeMod second = Mod(
            "second",
            "y"
        );
        first.OnSave = () =>
        {
            if (first.Saves == 1)
            {
                lifecycle.Register(late);
            }
        };
        lifecycle = StartNewTown(
            first,
            second
        );

        Save(lifecycle);

        Assert.All(
            new[] { first, second, late },
            mod => Assert.Equal(
                1,
                mod.EndedSaves
            )
        );
        Assert.Equal(
            "opened while saving",
            LoadedBy("late")
        );
        Assert.Equal(
            "y",
            LoadedBy("second")
        );
    }

    [Fact]
    public void ClosingRightAfterASave_DropsTheData_FromThatSaveOn()
    {
        SaveLifecycle lifecycle = null;
        FakeMod closing = Mod(
            "a",
            "one"
        );
        lifecycle = StartNewTown(
            closing,
            Mod(
                "b",
                "two"
            )
        );
        closing.AfterSave = () => lifecycle.Unregister(closing);

        Save(lifecycle);
        Assert.Null(LoadedBy("a"));
        Assert.Equal(
            "two",
            LoadedBy("b")
        );

        Save(lifecycle);
        Assert.Null(LoadedBy("a"));
        Assert.Equal(
            "two",
            LoadedBy("b")
        );
    }

    [Fact]
    public void ClosingDuringASave_DropsTheData_AndStillPutsBack()
    {
        SaveLifecycle lifecycle = null;
        FakeMod closing = Mod(
            "a",
            "one"
        );
        FakeMod other = Mod(
            "b",
            "two"
        );
        closing.OnSave = () => lifecycle.Unregister(closing);
        lifecycle = StartNewTown(
            closing,
            other
        );

        Save(lifecycle);

        Assert.Equal(
            1,
            closing.EndedSaves
        );
        Assert.Equal(
            1,
            other.EndedSaves
        );
        Assert.Null(LoadedBy("a"));
        Assert.Equal(
            "two",
            LoadedBy("b")
        );
    }

    [Fact]
    public void PutBack_RunsInReverse()
    {
        SaveLifecycle lifecycle = StartNewTown(
            Mod("a"),
            Mod("b"),
            Mod("c")
        );

        lifecycle.PutBack(lifecycle.BeginSave(FileName));

        Assert.Equal(
            new[] { "save a", "save b", "save c", "after c", "after b", "after a" },
            _calls
        );
    }

    [Fact]
    public void ModThatFailsToLoad_KeepsItsOldData()
    {
        Save(StartNewTown(Mod(
            "a",
            "precious"
        )));

        FakeMod broken = Mod(
            "a",
            "empty"
        );
        broken.LoadError = new InvalidOperationException("game update");
        SaveLifecycle lifecycle = Start(broken);
        Load(lifecycle);
        Save(lifecycle);
        Save(lifecycle);

        Assert.Equal(
            2,
            broken.EndedSaves
        );
        Assert.Equal(
            "precious",
            LoadedBy("a")
        );
    }

    [Fact]
    public void ModThatFailsToDetach_KeepsItsOldData_AndThePlayerIsWarned()
    {
        FakeMod mod = Mod(
            "a",
            "precious"
        );
        SaveLifecycle lifecycle = StartNewTown(mod);
        Save(lifecycle);

        mod.OnSave = () => throw new InvalidOperationException("broken");
        Save(lifecycle);
        Save(lifecycle);

        Assert.Contains(
            _log.Warnings,
            warning => warning.Contains(FileName) && warning.Contains("may contain changes from a")
        );
        Assert.Equal(
            "precious",
            LoadedBy("a")
        );
    }

    [Theory]
    [InlineData("{\"SaveDataEntry\":1,\"Value\":\"cut <half> emoji\"}")]
    [InlineData("{\"SaveDataEntry\":1,\"Value\":\"\\ud800\"}")]
    public void DataThatCantBeStored_OnlyAffectsItsOwner(string badData)
    {
        FakeMod bad = Mod(
            "bad",
            "good before"
        );
        FakeMod first = Mod(
            "a",
            "one"
        );
        FakeMod last = Mod(
            "z",
            "two"
        );
        SaveLifecycle lifecycle = StartNewTown(
            first,
            bad,
            last
        );
        Save(lifecycle);

        // Attributes can't carry half a surrogate pair, so it is put in here.
        bad.Data = badData.Replace(
            "<half>",
            "\uD800"
        );
        first.Data = "one, newer";
        last.Data = "two, newer";
        Save(lifecycle);

        Assert.Contains(
            _log.Errors,
            error => error.StartsWith("bad has data that can't be stored")
        );
        Assert.Equal(
            2,
            bad.EndedSaves
        );
        Assert.Equal(
            "one, newer",
            LoadedBy("a")
        );
        Assert.Equal(
            "two, newer",
            LoadedBy("z")
        );
        Assert.Equal(
            "good before",
            LoadedBy("bad")
        );
    }

    [Theory]
    [InlineData(59)]
    [InlineData(60)]
    [InlineData(61)]
    [InlineData(62)]
    [InlineData(63)]
    [InlineData(64)]
    [InlineData(200)]
    public void DeeplyNestedData_IsStored_WithEveryoneElses(int depth)
    {
        string nested = "{\"SaveDataEntry\":1,\"Value\":" + new string(
            '[',
            depth
        ) + new string(
            ']',
            depth
        ) + "}";
        Save(StartNewTown(
            Mod(
                "a",
                "one"
            ),
            Mod(
                "deep",
                nested
            ),
            Mod(
                "z",
                "two"
            )
        ));

        Assert.Empty(_log.Errors);
        Assert.Equal(
            "one",
            LoadedBy("a")
        );
        Assert.Equal(
            "two",
            LoadedBy("z")
        );
        Assert.Equal(
            nested,
            LoadedBy("deep")
        );
    }

    [Fact]
    public void FailureThatCantEvenBePrinted_OnlyAffectsItsOwner()
    {
        FakeMod first = Mod(
            "a",
            "one"
        );
        FakeMod badSave = Mod("bad detach");
        FakeMod badEnd = Mod("bad reattach");
        FakeMod last = Mod(
            "z",
            "two"
        );
        badSave.OnSave = () => throw new UnprintableException();
        badEnd.AfterSave = () => throw new UnprintableException();
        badEnd.LoadError = new UnprintableException();

        Save(StartNewTown(
            first,
            badSave,
            badEnd,
            last
        ));

        Assert.Equal(
            1,
            first.EndedSaves
        );
        Assert.Equal(
            1,
            last.EndedSaves
        );
        Assert.Contains(
            _log.Errors,
            error => error.Contains(nameof(UnprintableException))
        );
        Assert.Equal(
            "one",
            LoadedBy("a")
        );
        Assert.Equal(
            "two",
            LoadedBy("z")
        );
    }

    [Fact]
    public void HeldOutChanges_AreOutWhileTheGameSaves_AndBackBeforeSaved()
    {
        var town = new List<string> { "extra" };
        SaveLifecycle lifecycle = StartNewTown();
        SaveDataEntry<int> entry = new EntryRegistry(lifecycle).Open<int>(
            "a",
            null,
            null
        );
        entry.Saving += _ => entry.HoldOut.TakeOut(
            () => town.Remove("extra"),
            () => town.Add("extra")
        );
        int atSaved = -1;
        entry.Saved += () => atSaved = town.Count;

        SaveSession session = lifecycle.BeginSave(FileName);
        Assert.Empty(town);
        lifecycle.PutBack(session);

        Assert.Single(town);
        Assert.Equal(
            1,
            atSaved
        );
        Assert.Empty(session.NotClean);
    }

    [Fact]
    public void HandlerThatThrows_GetsEverythingItTookOutPutBack_BeforeTheGameSaves()
    {
        var town = new List<string> { "extra", "other" };
        SaveLifecycle lifecycle = StartNewTown();
        SaveDataEntry<int> entry = new EntryRegistry(lifecycle).Open<int>(
            "a",
            null,
            null
        );
        entry.Saving += _ => entry.HoldOut.TakeOut(
            () => town.Remove("other"),
            () => town.Add("other")
        );
        entry.Saving += _ =>
        {
            entry.HoldOut.TakeOut(
                () => town.Remove("extra"),
                () => town.Add("extra")
            );
            throw new InvalidOperationException("broken");
        };

        SaveSession session = lifecycle.BeginSave(FileName);

        Assert.Equal(
            new[] { "extra" },
            town
        );
        Assert.Equal(
            new[] { "a" },
            session.NotClean
        );
        lifecycle.PutBack(session);
        Assert.Equal(
            2,
            town.Count
        );
    }

    [Fact]
    public void ModThatThrows_GetsEverythingPutBack()
    {
        var town = new List<string> { "extra" };
        FakeMod mod = Mod(
            "a",
            "data"
        );
        mod.OnSave = () =>
        {
            mod.HoldOut.TakeOut(
                () => town.Remove("extra"),
                () => town.Add("extra")
            );
            throw new InvalidOperationException("broken");
        };

        SaveSession session = StartNewTown(mod).BeginSave(FileName);

        Assert.Single(town);
        Assert.Equal(
            new[] { "a" },
            session.NotClean
        );
    }

    [Fact]
    public void WhatStaysIn_IsNamed_WithACopyFromBefore()
    {
        FakeMod mod = Mod(
            "a",
            "data"
        );
        SaveLifecycle lifecycle = StartNewTown(mod);
        Save(lifecycle);
        byte[] clean = File.ReadAllBytes(SavePath);

        mod.OnSave = () => mod.HoldOut.TryTakeOutTogether(
            "worker 31",
            () => throw new InvalidOperationException("no")
        );
        lifecycle.PutBack(lifecycle.BeginSave(FileName));
        Assert.Single(Backups());
        Save(lifecycle);
        Save(lifecycle);

        string[] warnings = _log.Warnings.Where(warning => warning.Contains("may contain changes from a (worker 31)")).ToArray();
        string copy = Assert.Single(Backups());
        Assert.Equal(
            2,
            warnings.Length
        );
        Assert.All(
            warnings,
            warning => Assert.Contains(
                copy,
                warning
            )
        );
        Assert.Equal(
            clean,
            File.ReadAllBytes(copy)
        );
    }

    [Fact]
    public void LoadingATown_BacksItUp_WithItsModData()
    {
        Save(StartNewTown(Mod(
            "a",
            "data"
        )));

        Load(Start(Mod("a")));

        Assert.Equal(
            File.ReadAllBytes(SavePath),
            File.ReadAllBytes(Assert.Single(Backups()))
        );
        Assert.Equal(
            File.ReadAllBytes(CompanionPath),
            File.ReadAllBytes(Backups()[0].Replace(
                ".sav.bak",
                ".mods.dsv.bak"
            ))
        );
    }

    [Fact]
    public void SaveBackupsTurnedOff_MakesNone()
    {
        _settings.SaveBackups = 0;
        Save(StartNewTown(Mod(
            "a",
            "data"
        )));

        Load(Start(Mod("a")));

        Assert.Empty(Backups());
    }

    [Fact]
    public void BackupThatFails_DoesNotStopTheLoad()
    {
        File.WriteAllText(
            Path.Combine(
                _root,
                SaveArchive.FolderName
            ),
            "a file where the folder should be"
        );
        Save(StartNewTown(Mod(
            "a",
            "data"
        )));

        Assert.Equal(
            "data",
            LoadedBy("a")
        );
        Assert.Contains(
            _log.Warnings,
            warning => warning.Contains("Could not back up")
        );
    }

    [Fact]
    public void TypedEntry_WithAFailingLoadedHandler_KeepsItsOldData()
    {
        SaveLifecycle first = StartNewTown();
        new EntryRegistry(first).Open<List<int>>(
            "a",
            null,
            null
        ).Value = new List<int> { 1, 2, 3 };
        Save(first);

        SaveLifecycle broken = Start();
        SaveDataEntry<List<int>> entry = new EntryRegistry(broken).Open<List<int>>(
            "a",
            null,
            null
        );
        entry.Loaded += _ => throw new InvalidOperationException("game update");
        entry.Saving += _ => entry.Value = new List<int>();
        Load(broken);
        Save(broken);
        Save(broken);

        Assert.Contains(
            "game update",
            entry.LastError.Message
        );
        SaveLifecycle repaired = Start();
        SaveDataEntry<List<int>> after = new EntryRegistry(repaired).Open<List<int>>(
            "a",
            null,
            null
        );
        Load(repaired);
        Assert.Equal(
            new[] { 1, 2, 3 },
            after.Value
        );
    }

    [Fact]
    public void TypedEntry_WithAFailingSavingHandler_IsReported()
    {
        SaveLifecycle lifecycle = StartNewTown();
        SaveDataEntry<int> entry = new EntryRegistry(lifecycle).Open<int>(
            "a",
            null,
            null
        );
        entry.Saving += _ => throw new InvalidOperationException("broken");

        Save(lifecycle);

        Assert.Contains(
            _log.Warnings,
            warning => warning.Contains("may contain changes from a")
        );
        Assert.Contains(
            "broken",
            entry.LastError.Message
        );
    }

    [Fact]
    public void StorageTurnedOff_LeavesFilesAlone_ButStillDetaches()
    {
        Save(StartNewTown(Mod(
            "a",
            "good"
        )));
        byte[] before = File.ReadAllBytes(CompanionPath);

        FakeMod mod = Mod(
            "a",
            "defaults"
        );
        SaveLifecycle lifecycle = Start(mod);
        lifecycle.TurnStorageOff("the load hook is missing");
        lifecycle.StartWithoutSave(WorldLoadKind.NewGame);
        lifecycle.Tick(
            true,
            0
        );
        Save(
            lifecycle,
            gameWritesFile: false
        );

        Assert.Equal(
            1,
            mod.Saves
        );
        Assert.Equal(
            before,
            File.ReadAllBytes(CompanionPath)
        );
        Assert.Contains(
            _log.Warnings,
            warning => warning.Contains("the load hook is missing")
        );
        Assert.Equal(
            SaveDataProblem.FileNotWritten,
            Assert.Single(mod.NotWritten).Problem
        );
    }

    [Fact]
    public void SaveWithoutAnyWorldStart_StoresNothing()
    {
        Save(StartNewTown(Mod(
            "a",
            "good"
        )));
        byte[] before = File.ReadAllBytes(CompanionPath);

        Save(
            Start(Mod(
                "a",
                "defaults"
            )),
            gameWritesFile: false
        );

        Assert.Equal(
            before,
            File.ReadAllBytes(CompanionPath)
        );
    }

    [Fact]
    public void FailedLoad_DoesNotStoreThePreviousTownsData()
    {
        FakeMod mod = Mod(
            "a",
            "town B"
        );
        Save(StartNewTown(mod));
        byte[] before = File.ReadAllBytes(CompanionPath);
        mod.Data = "town A";
        SaveLifecycle lifecycle = StartNewTown(mod);

        lifecycle.BeginLoad(Location());
        lifecycle.EndLoad(false);
        lifecycle.Tick(
            true,
            0
        );
        Save(
            lifecycle,
            gameWritesFile: false
        );

        Assert.Equal(
            before,
            File.ReadAllBytes(CompanionPath)
        );
    }

    [Fact]
    public void SaveBeforeDelivery_StoresTheLoadedData_NotThePreviousTowns()
    {
        FakeMod mod = Mod(
            "a",
            "town B"
        );
        Save(StartNewTown(mod));
        mod.Data = "town A";
        SaveLifecycle lifecycle = StartNewTown(mod);

        lifecycle.BeginLoad(Location());
        lifecycle.EndLoad(true);
        lifecycle.Tick(
            false,
            0
        );
        Save(lifecycle);

        Assert.Equal(
            "town B",
            LoadedBy("a")
        );
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void UnreadableSave_StoresNothing(bool locationKnown)
    {
        Save(StartNewTown(Mod(
            "a",
            "good"
        )));
        File.WriteAllBytes(
            SavePath,
            new byte[] { 1, 2, 3 }
        );
        byte[] before = File.ReadAllBytes(CompanionPath);

        FakeMod mod = Mod(
            "a",
            "defaults"
        );
        SaveLifecycle lifecycle = Start(mod);
        lifecycle.BeginLoad(locationKnown ? Location() : null);
        lifecycle.EndLoad(true);
        lifecycle.Tick(
            true,
            0
        );
        Save(
            lifecycle,
            gameWritesFile: false
        );

        Assert.Null(mod.Loaded);
        Assert.Equal(
            SaveDataProblem.FileUnreadable,
            mod.LoadedWith.Problem
        );
        Assert.Single(mod.NotWritten);
        Assert.Equal(
            1,
            mod.EndedSaves
        );
        Assert.Equal(
            before,
            File.ReadAllBytes(CompanionPath)
        );
        Assert.NotEmpty(_log.Errors);
    }

    [Theory]
    [InlineData("{ cut off")]
    [InlineData("{\"Format\":\"GGT-MODDATA\",\"FormatVersion\":99,\"Records\":[]}")]
    [InlineData("{\"Format\":\"GGT-MODDATA\",\"FormatVersion\":3,\"Records\":[{\"HeaderHash\":\"x\",\"Mods\":[{\"ModId\":\"a\",\"ModVersion\":\"1\",\"Data\":{\"\":\"\\ud800\"}}]}]}")]
    public void DamagedFile_IsSetAside_AndTheTownCarriesOn(string damaged)
    {
        Save(StartNewTown(Mod(
            "a",
            "good"
        )));
        File.WriteAllText(
            CompanionPath,
            damaged
        );

        FakeMod mod = Mod(
            "a",
            "fresh start"
        );
        SaveLifecycle lifecycle = Start(mod);
        Load(lifecycle);
        Save(lifecycle);

        Assert.Null(mod.Loaded);
        Assert.Equal(
            SaveDataProblem.FileUnreadable,
            mod.LoadedWith.Problem
        );
        Assert.Equal(
            damaged,
            Encoding.UTF8.GetString(Assert.Single(SetAside()))
        );
        Assert.Contains(
            _log.Errors,
            error => error.Contains("DWC_Save_0.mods.dsv") && error.Contains("unreadable")
        );
        Assert.Equal(
            "fresh start",
            LoadedBy("a")
        );
    }

    [Fact]
    public void DamagedBackup_IsSetAside_WhenItIsTheOnlyCopy()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(BackupPath));
        SaveLifecycle quitWhileLocked = StartNewTown(Mod(
            "a",
            "good"
        ));
        using (BlockCompanionWrites())
        {
            Save(quitWhileLocked);
        }

        File.WriteAllText(
            BackupPath,
            "{ cut off"
        );

        SaveLifecycle lifecycle = Start(Mod(
            "a",
            "fresh start"
        ));
        Load(lifecycle);
        Save(lifecycle);

        Assert.Equal(
            "{ cut off",
            Encoding.UTF8.GetString(Assert.Single(SetAside()))
        );
        Assert.Equal(
            "fresh start",
            LoadedBy("a")
        );
    }

    [Fact]
    public void DamagedFile_ThatCantBeSetAside_IsNotOverwritten()
    {
        Save(StartNewTown(Mod(
            "a",
            "good"
        )));
        File.WriteAllText(
            CompanionPath,
            "{ cut off"
        );
        File.WriteAllText(
            Path.Combine(
                _root,
                "unreadable"
            ),
            "a file where the folder should be"
        );

        SaveLifecycle lifecycle = Start(Mod(
            "a",
            "fresh start"
        ));
        Load(lifecycle);
        Save(lifecycle);

        Assert.Equal(
            "{ cut off",
            File.ReadAllText(CompanionPath)
        );
    }

    [Fact]
    public void FileLockedDuringTheWholeLoad_IsNotOverwritten_AndLoadsAgainLater()
    {
        Save(StartNewTown(Mod(
            "a",
            "good"
        )));

        FakeMod mod = Mod(
            "a",
            "fresh start"
        );
        SaveLifecycle lifecycle = Start(mod);
        using (Lock(CompanionPath))
        {
            Load(lifecycle);
        }

        Assert.Null(mod.Loaded);
        Assert.Contains(
            _log.Errors,
            error => error.Contains("DWC_Save_0.mods.dsv") && error.Contains("load the save again")
        );
        Assert.Equal(
            "good",
            LoadedBy("a")
        );

        byte[] before = File.ReadAllBytes(CompanionPath);
        Save(lifecycle);
        Save(lifecycle);

        Assert.Equal(
            2,
            mod.EndedSaves
        );
        Assert.Equal(
            before,
            File.ReadAllBytes(CompanionPath)
        );
        Assert.Equal(
            before,
            Assert.Single(SetAside())
        );
    }

    [Fact]
    public void FileLockedOnlyAtFirst_IsReadOnceTheTownIsReady()
    {
        Save(StartNewTown(Mod(
            "a",
            "good"
        )));

        FakeMod mod = Mod(
            "a",
            "newer"
        );
        SaveLifecycle lifecycle = Start(mod);
        using (Lock(CompanionPath))
        {
            lifecycle.BeginLoad(Location());
        }

        lifecycle.EndLoad(true);
        lifecycle.Tick(
            true,
            0
        );
        Save(lifecycle);

        Assert.Equal(
            "good",
            mod.Loaded
        );
        Assert.Empty(_log.Errors);
        Assert.Equal(
            "newer",
            LoadedBy("a")
        );
    }

    [Fact]
    public void StorageTurnedOff_KeepsACopyOfDataWhoseSaveIsReplaced()
    {
        Save(StartNewTown(Mod(
            "a",
            "good"
        )));
        byte[] before = File.ReadAllBytes(CompanionPath);

        SaveLifecycle lifecycle = Start(Mod(
            "a",
            "newer"
        ));
        lifecycle.TurnStorageOff("a hook is missing");
        Save(lifecycle);

        Assert.Equal(
            before,
            Assert.Single(SetAside())
        );
    }

    [Fact]
    public void FileLockedWhileSaving_UntilTheGameQuits_LoadsFromTheConfigCopy()
    {
        FakeMod mod = Mod(
            "a",
            "older"
        );
        SaveLifecycle lifecycle = StartNewTown(mod);
        Save(lifecycle);

        mod.Data = "newest";
        using (BlockCompanionWrites())
        {
            Save(lifecycle);
        }

        Assert.Empty(mod.NotWritten);
        Assert.Contains(
            _log.Warnings,
            warning => warning.Contains("DWC_Save_0.mods.dsv") && warning.Contains("kept under BepInEx/config")
        );
        Assert.Equal(
            "newest",
            LoadedBy("a")
        );
    }

    [Fact]
    public void FileLockedWhileSaving_IsWrittenOnceItIsFree()
    {
        SaveLifecycle lifecycle = StartNewTown(Mod(
            "a",
            "one"
        ));
        using (BlockCompanionWrites())
        {
            Save(lifecycle);
            for (int second = 0; second < 5; second++)
            {
                lifecycle.Tick(
                    true,
                    second * 1000
                );
            }
        }

        lifecycle.Tick(
            true,
            4500
        );
        Assert.False(File.Exists(CompanionPath));
        lifecycle.Tick(
            true,
            5000
        );

        Assert.Equal(
            "one",
            CompanionStore.Read(CompanionPath).Records[0].Entries["a"].Data
        );
        Assert.False(File.Exists(BackupPath));
        Assert.Single(_log.Warnings);
    }

    [Fact]
    public void FileAndBackupBothLockedWhileSaving_IsStillWrittenOnceItIsFree()
    {
        File.WriteAllText(
            Path.Combine(
                _root,
                "backups"
            ),
            "a file where the folder should be"
        );
        FakeMod mod = Mod(
            "a",
            "one"
        );
        FakeMod withoutData = Mod("b");
        SaveLifecycle lifecycle = StartNewTown(
            mod,
            withoutData
        );
        using (BlockCompanionWrites())
        {
            Save(lifecycle);
        }

        Assert.Equal(
            SaveDataProblem.FileNotWritten,
            Assert.Single(mod.NotWritten).Problem
        );
        Assert.Empty(withoutData.NotWritten);

        lifecycle.Tick(
            true,
            0
        );

        Assert.Equal(
            "one",
            CompanionStore.Read(CompanionPath).Records[0].Entries["a"].Data
        );
    }

    [Theory]
    [InlineData(true, "two")]
    [InlineData(false, "one")]
    public void NewerSaveWhileStillLocked_ReplacesTheWaitingOne(
        bool gameWritesNewerSave,
        string expected
    )
    {
        FakeMod mod = Mod(
            "a",
            "one"
        );
        SaveLifecycle lifecycle = StartNewTown(mod);
        using (BlockCompanionWrites())
        {
            Save(lifecycle);
            mod.Data = "two";
            Save(
                lifecycle,
                gameWritesNewerSave
            );
        }

        lifecycle.Tick(
            true,
            0
        );

        Assert.Equal(
            "two",
            CompanionStore.Read(CompanionPath).Records[0].Entries["a"].Data
        );
        Assert.Equal(
            expected,
            LoadedBy("a")
        );
    }

    [Fact]
    public void LockedWhileSaving_AndTheGamesWriteFails_TheOldSaveStillFindsItsData()
    {
        FakeMod mod = Mod(
            "a",
            "one"
        );
        SaveLifecycle lifecycle = StartNewTown(mod);
        Save(lifecycle);

        mod.Data = "two";
        using (BlockCompanionWrites())
        {
            Save(
                lifecycle,
                gameWritesFile: false
            );
        }

        lifecycle.Tick(
            true,
            0
        );

        Assert.Equal(
            "one",
            LoadedBy("a")
        );
    }

    [Fact]
    public void SaveDeletedWhileLocked_IsNotWrittenLater()
    {
        SaveLifecycle lifecycle = StartNewTown(Mod(
            "a",
            "one"
        ));
        using (BlockCompanionWrites())
        {
            Save(lifecycle);
            File.Delete(SavePath);
            lifecycle.SaveDeleted(Location());
        }

        lifecycle.Tick(
            true,
            0
        );

        Assert.False(File.Exists(CompanionPath));
        Assert.False(File.Exists(BackupPath));
    }

    [Fact]
    public void MissingHeader_StoresNothing_AndTheNextSaveCatchesUp()
    {
        SaveLifecycle lifecycle = StartNewTown(Mod(
            "a",
            "one"
        ));
        SaveSession session = lifecycle.BeginSave(FileName);
        lifecycle.PutBack(session);
        lifecycle.Store(
            session,
            Location(),
            null,
            true
        );
        Assert.False(File.Exists(CompanionPath));

        Save(lifecycle);

        Assert.Equal(
            "one",
            LoadedBy("a")
        );
    }

    [Fact]
    public void CompanionsUnusable_StoresUnderConfig()
    {
        Save(
            StartNewTown(Mod(
                "a",
                "one"
            )),
            companionsUsable: false
        );

        Assert.False(File.Exists(CompanionPath));
        Assert.Equal(
            "one",
            LoadedBy("a")
        );
    }

    [Fact]
    public void ALoadedHandler_FindsAllDataOfItsOwnTown()
    {
        SaveTownOne();
        SaveLifecycle lifecycle = Start();
        var entries = new EntryRegistry(lifecycle);
        SaveDataEntry<List<string>> main = Open(
            entries,
            "a"
        );
        SaveDataEntry<List<string>> extra = Open(
            entries,
            "a",
            "extra"
        );
        var seen = new List<string>();
        main.Loaded += _ => seen.Add($"{main.World}: {string.Join(",", extra.Value)}");
        Load(lifecycle);

        lifecycle.StartWithoutSave(WorldLoadKind.NewGame);

        Assert.Empty(main.Value);
        Assert.Null(main.World);
        lifecycle.Tick(
            true,
            0
        );
        Load(lifecycle);
        Assert.Equal(
            new[] { "SaveFile: extra1", "NewGame: ", "SaveFile: extra1" },
            seen
        );
    }

    [Fact]
    public void ASaveInsideALoadedHandler_KeepsTheDataOfModsThatAreStillWaiting()
    {
        SaveTownOne();
        SaveLifecycle lifecycle = Start();
        var entries = new EntryRegistry(lifecycle);
        SaveDataEntry<List<string>> main = Open(
            entries,
            "a"
        );
        SaveDataEntry<List<string>> extra = Open(
            entries,
            "a",
            "extra"
        );
        string tracked = "from the last town";
        string loaded = null;
        extra.Saving += lines =>
        {
            lines.Clear();
            lines.Add(tracked);
        };
        extra.Loaded += lines => loaded = tracked = string.Join(
            ",",
            lines
        );
        main.Loaded += _ => Save(lifecycle);

        Load(lifecycle);

        Assert.Equal(
            "extra1",
            loaded
        );
        SaveLifecycle again = Start();
        SaveDataEntry<List<string>> after = Open(
            new EntryRegistry(again),
            "a",
            "extra"
        );
        Load(again);
        Assert.Equal(
            new[] { "extra1" },
            after.Value
        );
    }

    [Fact]
    public void AHandlerAddedByAnotherLoadedHandler_RunsOnce()
    {
        SaveLifecycle lifecycle = Start();
        var entries = new EntryRegistry(lifecycle);
        SaveDataEntry<List<string>> main = Open(
            entries,
            "a"
        );
        SaveDataEntry<List<string>> extra = Open(
            entries,
            "a",
            "extra"
        );
        int calls = 0;
        main.Loaded += _ => extra.Loaded += _ => calls++;

        lifecycle.StartWithoutSave(WorldLoadKind.NewGame);
        lifecycle.Tick(
            true,
            0
        );

        Assert.Equal(
            1,
            calls
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AFailingLoadedHandler_InATownWithoutData_StoresNothing(bool savesFirst)
    {
        SaveLifecycle lifecycle = Start();
        SaveDataEntry<List<string>> entry = Open(
            new EntryRegistry(lifecycle),
            "a"
        );
        entry.Loaded += lines =>
        {
            if (savesFirst)
            {
                Save(lifecycle);
            }

            lines.Add("half");
            throw new InvalidOperationException("stopped halfway");
        };
        lifecycle.StartWithoutSave(WorldLoadKind.NewGame);
        lifecycle.Tick(
            true,
            0
        );

        Save(lifecycle);

        Assert.Null(LoadedBy("a"));
    }

    [Fact]
    public void ClosedBeforeAnyTown_IsDroppedFromEveryTown()
    {
        SaveTownOne();
        SaveLifecycle lifecycle = Start();
        var entries = new EntryRegistry(lifecycle);
        Open(
            entries,
            "a"
        );
        Open(
            entries,
            "a",
            "extra"
        );
        entries.Close(
            "a",
            "extra"
        );

        for (int i = 0; i < 2; i++)
        {
            Load(lifecycle);
            Save(lifecycle);
        }

        Assert.NotNull(LoadedBy("a"));
        Assert.Null(LoadedBy("a/extra"));
    }

    [Fact]
    public void UnchangedData_KeepsTheVersionThatWroteIt()
    {
        FakeMod mod = Mod(
            "a",
            "one"
        );
        Save(StartNewTown(mod));

        _versions["a"] = "2.0.0";
        SaveLifecycle updated = Start(mod);
        Load(updated);
        Save(updated);
        Assert.Equal(
            "1.0.0",
            CompanionStore.Read(CompanionPath).Records[0].Entries["a"].ModVersion
        );

        mod.Data = "two";
        Save(updated);
        Assert.Equal(
            "2.0.0",
            CompanionStore.Read(CompanionPath).Records[0].Entries["a"].ModVersion
        );
    }

    [Fact]
    public void BackupOfASaveWithDamagedModData_DoesNotReplaceTheOneFromBeforeMods()
    {
        _settings.SaveBackups = 1;
        File.WriteAllBytes(
            SavePath,
            FakeSave.Build(meta: "{\"Date\":0}")
        );
        Load(Start());
        string fromBeforeMods = Assert.Single(Backups());
        Save(StartNewTown(Mod(
            "a",
            "good"
        )));
        File.WriteAllText(
            CompanionPath,
            "{ cut off"
        );

        Load(Start(Mod("a")));

        Assert.Contains(
            fromBeforeMods,
            Backups()
        );
        Assert.Single(
            Backups(),
            path => path.Contains(SaveArchive.NoModData)
        );
    }

    [Fact]
    public void BackupOfASave_HasItsModData_WhenThatIsOnlyUnderConfig()
    {
        SaveLifecycle lifecycle = StartNewTown(Mod(
            "a",
            "good"
        ));
        using (BlockCompanionWrites())
        {
            Save(lifecycle);
        }

        Load(Start(Mod("a")));

        string copy = Assert.Single(Backups());
        CompanionFile modData = CompanionStore.Read(copy.Replace(
            ".sav.bak",
            ".mods.dsv.bak"
        ));
        Assert.Equal(
            "good",
            modData.Records[0].Entries["a"].Data
        );
    }

    [Theory]
    [InlineData("{ cut off")]
    [InlineData("{\"Format\":\"GGT-MODDATA\",\"FormatVersion\":99,\"Records\":[]}")]
    public void ADamagedFile_InTheSlotOfAnotherTownsSave_IsCopiedOnceBeforeItIsReplaced(string damaged)
    {
        File.WriteAllText(
            CompanionPath,
            damaged
        );
        SaveLifecycle lifecycle = StartNewTown(Mod(
            "a",
            "new town"
        ));

        Save(lifecycle);
        Save(lifecycle);

        Assert.Equal(
            damaged,
            Encoding.UTF8.GetString(Assert.Single(SetAside()))
        );
        Assert.Contains(
            _log.Warnings,
            warning => warning.Contains("a copy is kept at")
        );
        Assert.Equal(
            "new town",
            LoadedBy("a")
        );
    }

    [Fact]
    public void ADamagedFile_ThatCantBeCopied_StaysUntilItCan()
    {
        File.WriteAllText(
            CompanionPath,
            "{ cut off"
        );
        string blocker = Path.Combine(
            _root,
            "unreadable"
        );
        File.WriteAllText(
            blocker,
            "a file where the folder should be"
        );
        SaveLifecycle lifecycle = StartNewTown(Mod(
            "a",
            "new town"
        ));

        Save(lifecycle);
        Assert.Equal(
            "{ cut off",
            File.ReadAllText(CompanionPath)
        );
        Assert.Equal(
            "new town",
            LoadedBy("a")
        );

        File.Delete(blocker);
        lifecycle.Tick(
            true,
            2000
        );
        Assert.Single(SetAside());
        Assert.NotNull(CompanionStore.Read(CompanionPath));
    }

    [Fact]
    public void DeletedSave_TakesItsFilesWithIt()
    {
        SaveLifecycle lifecycle = StartNewTown(Mod(
            "a",
            "one"
        ));
        Save(lifecycle);
        lifecycle.SaveDeleted(Location());
        Assert.True(File.Exists(CompanionPath));

        File.Delete(SavePath);
        lifecycle.SaveDeleted(Location());

        Assert.False(File.Exists(CompanionPath));
        Assert.False(File.Exists(BackupPath));
    }

    [Fact]
    public void ModsThatAddToTheTown_AreLoadedBeforeItIsFilled_AndAllOthersAfter()
    {
        FakeMod[] mods = new[] { "shop", "belts/actors", "belts" }.Select(id => Mod(id)).ToArray();
        foreach (FakeMod mod in mods)
        {
            mod.OnLoad = () => _calls.Add(mod.Id);
        }

        SaveLifecycle lifecycle = Start(mods);
        lifecycle.Filler = new FakeFiller(
            "belts",
            () => _calls.Add("fill")
        );

        lifecycle.StartWithoutSave(WorldLoadKind.NewGame);
        lifecycle.Tick(
            true,
            0
        );
        lifecycle.Tick(
            true,
            0
        );

        Assert.Equal(
            new[] { "belts/actors", "belts", "fill", "shop" },
            _calls
        );
    }

    [Fact]
    public void WhenFillingTheTownFails_OtherModsStillGetTheirData()
    {
        Save(StartNewTown(Mod(
            "a",
            "one"
        )));
        FakeMod mod = Mod("a");
        SaveLifecycle lifecycle = Start(mod);
        lifecycle.Filler = new FakeFiller(
            "belts",
            () => throw new InvalidOperationException("no belts today")
        );

        Load(lifecycle);

        Assert.Equal(
            "one",
            mod.Loaded
        );
        Assert.Contains(
            _log.Errors,
            error => error.Contains("no belts today")
        );
    }

    [Fact]
    public void PlacedProps_LeaveTheTownLast_AndAreBackFirst()
    {
        SaveLifecycle lifecycle = StartNewTown(
            new FakeMod(
                "belts/actors",
                _calls
            )
            {
                ValueType = typeof(ActorsData),
            },
            Mod("belts"),
            Mod("shop")
        );

        Save(lifecycle);

        Assert.Equal(
            new[]
            {
                "save belts", "save shop", "save belts/actors",
                "after belts/actors", "after shop", "after belts",
            },
            _calls
        );
    }

    private string SavePath => Path.Combine(
        _root,
        "Town",
        FileName
    );

    private string CompanionPath => CompanionStore.PathFor(SavePath);

    private string BackupPath => new BackupStore(Path.Combine(
        _root,
        "backups"
    )).PathFor(
        "Town",
        FileName
    );

    /// <summary>Starts the game again with these mods installed.</summary>
    private SaveLifecycle Start(params FakeMod[] mods)
    {
        _log = new FakeLog();
        var lifecycle = new SaveLifecycle(
            _log,
            _settings,
            "9.8.7",
            _versions.GetValueOrDefault,
            new BackupStore(Path.Combine(
                _root,
                "backups"
            )),
            new UnreadableDataStore(Path.Combine(
                _root,
                "unreadable"
            )),
            new SaveArchive(() => Path.Combine(
                _root,
                SaveArchive.FolderName
            ))
        );
        foreach (FakeMod mod in mods)
        {
            lifecycle.Register(mod);
        }

        return lifecycle;
    }

    private SaveLocation Location()
    {
        return new SaveLocation(
            FileName,
            "Town",
            SavePath
        );
    }

    private void Save(
        SaveLifecycle lifecycle,
        bool gameWritesFile = true,
        bool companionsUsable = true
    )
    {
        string meta = "{\"Date\":" + ++_date + "}";
        SaveSession session = lifecycle.BeginSave(FileName);
        lifecycle.PutBack(session);
        lifecycle.Store(
            session,
            Location(),
            Encoding.UTF8.GetBytes(meta),
            companionsUsable
        );
        if (gameWritesFile)
        {
            File.WriteAllBytes(
                SavePath,
                FakeSave.Build(meta: meta)
            );
        }
    }

    private void Load(SaveLifecycle lifecycle)
    {
        lifecycle.BeginLoad(Location());
        lifecycle.EndLoad(true);
        lifecycle.Tick(
            true,
            0
        );
    }

    private SaveLifecycle StartNewTown(params FakeMod[] mods)
    {
        SaveLifecycle lifecycle = Start(mods);
        lifecycle.StartWithoutSave(WorldLoadKind.NewGame);
        lifecycle.Tick(
            true,
            0
        );
        return lifecycle;
    }

    private FakeMod Mod(
        string id,
        string data = null
    )
    {
        _versions.TryAdd(
            EntryRegistry.OwnerOf(id),
            "1.0.0"
        );
        return new FakeMod(
            id,
            _calls
        )
        {
            Data = data,
        };
    }

    private byte[][] SetAside()
    {
        string folder = Path.Combine(
            _root,
            "unreadable"
        );
        return Directory.Exists(folder)
            ? Directory.GetFiles(
                folder,
                "*",
                SearchOption.AllDirectories
            ).Select(File.ReadAllBytes).ToArray()
            : Array.Empty<byte[]>();
    }

    private string[] Backups()
    {
        string folder = Path.Combine(
            _root,
            SaveArchive.FolderName,
            "Town"
        );
        return Directory.Exists(folder) ? Directory.GetFiles(
            folder,
            "*.sav.bak"
        ) : Array.Empty<string>();
    }

    /// <summary>Makes writing the companion file fail while it stays readable.</summary>
    private IDisposable BlockCompanionWrites()
    {
        return new Blocker(CompanionPath + CompanionStore.TempSuffix);
    }

    /// <summary>Makes two towns, each with a mod's main and extra data, and leaves town 1 in the slot.</summary>
    private void SaveTownOne()
    {
        SaveLifecycle lifecycle = Start();
        var entries = new EntryRegistry(lifecycle);
        SaveDataEntry<List<string>> main = Open(
            entries,
            "a"
        );
        SaveDataEntry<List<string>> extra = Open(
            entries,
            "a",
            "extra"
        );
        lifecycle.StartWithoutSave(WorldLoadKind.NewGame);
        lifecycle.Tick(
            true,
            0
        );
        main.Value.Add("main1");
        extra.Value.Add("extra1");
        Save(lifecycle);
    }

    private string LoadedBy(string id)
    {
        FakeMod mod = Mod(id);
        Load(Start(mod));
        return mod.Loaded;
    }

    /// <summary>Stands for the props of one mod.</summary>
    private sealed class FakeFiller : ITownFiller
    {
        private readonly string _owner;
        private readonly Action _fill;

        public FakeFiller(
            string owner,
            Action fill
        )
        {
            _owner = owner;
            _fill = fill;
        }

        public bool IsOwner(string modId)
        {
            return modId == _owner;
        }

        public void Fill()
        {
            _fill();
        }
    }

    /// <summary>A folder where a file should be written.</summary>
    private sealed class Blocker : IDisposable
    {
        private readonly string _path;

        public Blocker(string path)
        {
            _path = path;
            Directory.CreateDirectory(path);
        }

        public void Dispose()
        {
            Directory.Delete(_path);
        }
    }

    [UnsupportedOSPlatform("windows")]
    private sealed class Unlock : IDisposable
    {
        private readonly string _path;
        private readonly UnixFileMode _mode;

        public Unlock(
            string path,
            UnixFileMode mode
        )
        {
            _path = path;
            _mode = mode;
        }

        public void Dispose()
        {
            File.SetUnixFileMode(
                _path,
                _mode
            );
        }
    }

    private sealed class UnprintableException : Exception
    {
        public override string ToString()
        {
            throw new InvalidOperationException("can't be printed");
        }
    }

    private sealed class FakeMod : IOpenEntry
    {
        private readonly List<string> _calls;

        public FakeMod(
            string id,
            List<string> calls
        )
        {
            Id = id;
            _calls = calls;
        }

        public string Id { get; }

        public Type ValueType { get; init; } = typeof(string);

        public SaveHoldOut HoldOut { get; } = new();

        public string Data { get; set; }

        public string Loaded { get; private set; }

        public SaveDataError LoadedWith { get; private set; }

        public List<SaveDataError> NotWritten { get; } = new();

        public int Saves { get; private set; }

        public int EndedSaves { get; private set; }

        public Action OnSave { get; set; }

        public Action AfterSave { get; set; }

        public Action OnLoad { get; set; }

        public Exception LoadError { get; set; }

        public bool SavingFailed => false;

        public void LeaveWorld()
        {
            Loaded = null;
        }

        public string BeginSave()
        {
            Saves++;
            _calls.Add("save " + Id);
            OnSave?.Invoke();
            return Data;
        }

        public void EndSave()
        {
            EndedSaves++;
            _calls.Add("after " + Id);
            AfterSave?.Invoke();
        }

        public void ReportNotWritten(SaveDataError error)
        {
            NotWritten.Add(error);
        }

        public void TakeIn(
            string data,
            WorldLoadKind kind,
            SaveDataError error
        )
        {
            Loaded = data;
            LoadedWith = error;
            if (LoadError != null)
            {
                throw LoadError;
            }
        }

        public void RaiseLoaded()
        {
            OnLoad?.Invoke();
        }
    }
}
