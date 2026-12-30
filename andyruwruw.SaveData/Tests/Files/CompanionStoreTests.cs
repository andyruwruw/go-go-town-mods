using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using GoGoTownMods.SaveData.Core;
using Xunit;

namespace GoGoTownMods.Tests.SaveData;

public sealed class CompanionStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        "ggt-companion-" + Guid.NewGuid().ToString("N")
    );

    private static CompanionFile Contents(string data)
    {
        var file = new CompanionFile();
        file.Records.Add(CompanionRecord.Create(
            Encoding.UTF8.GetBytes("{\"Date\":1}"),
            "DWC_Save_0.sav",
            new Dictionary<string, StoredEntry>
            {
                ["mod.a"] = new(
                    data,
                    "1.0.0"
                ),
            }
        ));
        return file;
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
    public void PathFor_ReplacesSaveExtension()
    {
        string save = Path.Combine(
            _root,
            "Town",
            "DWC_Autosave_3.sav"
        );

        Assert.Equal(
            Path.Combine(
                _root,
                "Town",
                "DWC_Autosave_3.mods.dsv"
            ),
            CompanionStore.PathFor(save)
        );
        Assert.Equal(
            save,
            CompanionStore.SavePathFor(CompanionStore.PathFor(save))
        );
    }

    [Fact]
    public void Names_AreNeverListedAsSaves()
    {
        string companion = CompanionStore.PathFor("DWC_Save_0.sav");
        string temp = companion + CompanionStore.TempSuffix;

        Assert.False(companion.EndsWith(
            ".sav",
            StringComparison.OrdinalIgnoreCase
        ));
        Assert.EndsWith(
            ".dsv",
            companion,
            StringComparison.OrdinalIgnoreCase
        );
        Assert.False(temp.EndsWith(
            ".dsv",
            StringComparison.OrdinalIgnoreCase
        ));
        Assert.False(temp.EndsWith(
            ".sav",
            StringComparison.OrdinalIgnoreCase
        ));
    }

    [Theory]
    [InlineData(".dsv", true)]
    [InlineData(".DSV", true)]
    [InlineData(".mods.dsv", true)]
    [InlineData(".sav", false)]
    [InlineData(".sv2", false)]
    [InlineData(".", false)]
    [InlineData(null, false)]
    public void ConflictsWithSaveExtension(
        string extension,
        bool conflicts
    )
    {
        Assert.Equal(
            conflicts,
            CompanionStore.ConflictsWithSaveExtension(extension)
        );
    }

    [Fact]
    public void WriteThenRead_RoundTripsAndLeavesNoTemp()
    {
        Directory.CreateDirectory(_root);
        string path = Path.Combine(
            _root,
            "DWC_Save_0.mods.dsv"
        );

        CompanionStore.Write(
            path,
            Contents("one")
        );
        CompanionStore.Write(
            path,
            Contents("two")
        );

        Assert.Equal(
            "two",
            CompanionStore.Read(path).Records[0].Entries["mod.a"].Data
        );
        Assert.Single(Directory.GetFiles(_root));
    }

    [Fact]
    public void Read_MissingOrCorrupt_IsNull()
    {
        Directory.CreateDirectory(_root);
        string corrupt = Path.Combine(
            _root,
            "bad.mods.dsv"
        );
        File.WriteAllText(
            corrupt,
            "{oops"
        );

        Assert.Null(CompanionStore.Read(Path.Combine(
            _root,
            "none.mods.dsv"
        )));
        Assert.Null(CompanionStore.Read(corrupt));
        Assert.Null(CompanionStore.Read(null));
    }

    [Fact]
    public void Read_WorksWhileAnotherReaderHoldsTheFile()
    {
        Directory.CreateDirectory(_root);
        string path = Path.Combine(
            _root,
            "DWC_Save_0.mods.dsv"
        );
        CompanionStore.Write(
            path,
            Contents("x")
        );

        using var other = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read
        );

        Assert.Equal(
            "x",
            CompanionStore.Read(path).Records[0].Entries["mod.a"].Data
        );
    }

    [Fact]
    public void Write_WhileFileIsLocked_ThrowsAndKeepsOldContentsWithNoTemp()
    {
        Directory.CreateDirectory(_root);
        string path = Path.Combine(
            _root,
            "DWC_Save_0.mods.dsv"
        );
        CompanionStore.Write(
            path,
            Contents("old")
        );

        using (new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.None
        ))
        {
            Assert.ThrowsAny<Exception>(() => CompanionStore.Write(
                path,
                Contents("new")
            ));
        }

        Assert.Equal(
            "old",
            CompanionStore.Read(path).Records[0].Entries["mod.a"].Data
        );
        Assert.Single(Directory.GetFiles(_root));
    }

    [Fact]
    public void Delete_RemovesOnlyExistingFile()
    {
        Directory.CreateDirectory(_root);
        string path = Path.Combine(
            _root,
            "DWC_Save_0.mods.dsv"
        );
        CompanionStore.Write(
            path,
            Contents("x")
        );

        Assert.True(CompanionStore.Delete(path));
        Assert.False(File.Exists(path));
        Assert.False(CompanionStore.Delete(path));
    }

    [Fact]
    public void SweepOrphans_RemovesCompanionsOfDeletedSavesAndStrayTemps()
    {
        string town = Path.Combine(
            _root,
            "Town"
        );
        FakeSave.WriteTemp(
            town,
            FakeSave.Build(),
            "DWC_Save_0.sav"
        );
        FakeSave.WriteTemp(
            town,
            new byte[] { 1 },
            "DWC_Save_0.mods.dsv"
        );
        FakeSave.WriteTemp(
            town,
            new byte[] { 1 },
            "DWC_Save_1.mods.dsv"
        );
        FakeSave.WriteTemp(
            town,
            new byte[] { 1 },
            "DWC_Save_0.mods.dsv.tmp"
        );
        FakeSave.WriteTemp(
            town,
            new byte[] { 1 },
            "profile.json"
        );
        FakeSave.WriteTemp(
            town,
            new byte[] { 1 },
            "other.dsv"
        );

        Assert.Equal(
            2,
            CompanionStore.SweepOrphans(_root)
        );
        Assert.True(File.Exists(Path.Combine(
            town,
            "DWC_Save_0.sav"
        )));
        Assert.True(File.Exists(Path.Combine(
            town,
            "DWC_Save_0.mods.dsv"
        )));
        Assert.False(File.Exists(Path.Combine(
            town,
            "DWC_Save_1.mods.dsv"
        )));
        Assert.False(File.Exists(Path.Combine(
            town,
            "DWC_Save_0.mods.dsv.tmp"
        )));
        Assert.True(File.Exists(Path.Combine(
            town,
            "profile.json"
        )));
        Assert.True(File.Exists(Path.Combine(
            town,
            "other.dsv"
        )));
    }

    [Fact]
    public void SweepOrphans_MissingRoot_DoesNothing()
    {
        Assert.Equal(
            0,
            CompanionStore.SweepOrphans(Path.Combine(
                _root,
                "nope"
            ))
        );
    }
}
