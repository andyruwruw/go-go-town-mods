using System;
using System.IO;
using System.Linq;
using GoGoTownMods.SaveData.Core;
using Xunit;

namespace GoGoTownMods.Tests.SaveData;

public sealed class SaveArchiveTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        "ggt-archive-" + Guid.NewGuid().ToString("N")
    );

    private readonly DateTime _start = new(
        2026,
        12,
        23,
        10,
        0,
        0
    );

    private readonly SaveArchive _archive;
    private readonly SaveLocation _save;

    public SaveArchiveTests()
    {
        string town = Path.Combine(
            _root,
            "Saves",
            "Town"
        );
        Directory.CreateDirectory(town);
        _archive = new SaveArchive(() => Path.Combine(
            _root,
            SaveArchive.FolderName
        ));
        _save = new SaveLocation(
            "DWC_Save_0.sav",
            "Town",
            Path.Combine(
                town,
                "DWC_Save_0.sav"
            )
        );
    }

    public void Dispose()
    {
        Directory.Delete(
            _root,
            true
        );
    }

    [Fact]
    public void KeepsTheSaveAndItsModData()
    {
        File.WriteAllText(
            _save.CompanionPath,
            "mod data"
        );

        string copy = Keep(1);

        Assert.StartsWith(
            "2026-12-23_10-01-00_DWC_Save_0_",
            Path.GetFileName(copy)
        );
        Assert.EndsWith(
            ".sav.bak",
            copy
        );
        Assert.Equal(
            File.ReadAllBytes(_save.SavePath),
            File.ReadAllBytes(copy)
        );
        Assert.Equal(
            "mod data",
            File.ReadAllText(copy.Replace(
                ".sav.bak",
                ".mods.dsv.bak"
            ))
        );
        Assert.Equal(
            2,
            Copies().Length
        );
    }

    [Fact]
    public void NothingTheGameOrSteamCloudPicksUp()
    {
        File.WriteAllText(
            _save.CompanionPath,
            "mod data"
        );
        Keep(1);

        Assert.All(
            Copies(),
            name => Assert.EndsWith(
                ".bak",
                name
            )
        );
    }

    [Fact]
    public void KeepsOnlyTheNewest_WithTheirModData()
    {
        File.WriteAllText(
            _save.CompanionPath,
            "mod data"
        );
        for (int date = 1; date <= 5; date++)
        {
            Keep(
                date,
                keep: 3
            );
        }

        string[] copies = Copies();
        Assert.Equal(
            6,
            copies.Length
        );
        Assert.Contains(
            "_10-03-",
            copies[0]
        );
    }

    [Fact]
    public void NewestCopyWithoutModData_SurvivesNewerOnes()
    {
        Keep(
            1,
            hasModData: false
        );
        string lastWithout = Keep(
            2,
            hasModData: false
        );
        for (int date = 3; date <= 8; date++)
        {
            Keep(
                date,
                keep: 2
            );
        }

        Assert.Equal(
            3,
            Copies().Length
        );
        Assert.True(File.Exists(lastWithout));
    }

    [Fact]
    public void LoadingTheSameSaveAgain_ReplacesItsCopy()
    {
        Keep(
            1,
            minute: 1
        );
        Keep(
            2,
            minute: 2
        );
        string again = Keep(
            1,
            minute: 3
        );

        Assert.Equal(
            2,
            Copies().Length
        );
        Assert.True(File.Exists(again));
    }

    [Fact]
    public void LoadingTheSameSaveAgain_DoesNotCostAnotherSaveItsCopy()
    {
        for (int date = 1; date <= 3; date++)
        {
            Keep(
                date,
                keep: 3,
                minute: date
            );
        }

        Keep(
            3,
            keep: 3,
            minute: 9
        );

        Assert.Equal(
            3,
            Copies().Length
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NotACompleteSave_IsNotCopied(bool halfWritten)
    {
        byte[] save = FakeSave.Build(1000);
        File.WriteAllBytes(
            _save.SavePath,
            halfWritten ? save[..^200] : new byte[] { 1, 2, 3 }
        );

        Assert.Null(_archive.Keep(
            _save,
            null,
            true,
            10,
            _start
        ));
        Assert.False(Directory.Exists(Path.Combine(
            _root,
            SaveArchive.FolderName
        )));
    }

    private string Keep(
        int date,
        bool hasModData = true,
        int keep = 10,
        int? minute = null
    )
    {
        File.WriteAllBytes(
            _save.SavePath,
            FakeSave.Build(meta: "{\"Date\":" + date + "}")
        );
        return _archive.Keep(
            _save,
            null,
            hasModData,
            keep,
            _start.AddMinutes(minute ?? date)
        );
    }

    private string[] Copies()
    {
        return Directory.GetFiles(Path.Combine(
            _root,
            SaveArchive.FolderName,
            "Town"
        )).Select(Path.GetFileName).OrderBy(
            name => name,
            StringComparer.Ordinal
        ).ToArray();
    }
}
