using System;
using System.IO;
using GoGoTownMods.SaveData.Core;
using Xunit;

namespace GoGoTownMods.Tests.SaveData;

public sealed class UnreadableDataStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        "ggt-unreadable-" + Guid.NewGuid().ToString("N")
    );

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
    public void Keep_WritesTheDataUnderTheEntry()
    {
        var store = new UnreadableDataStore(_root);

        string path = store.Keep(
            "my.mod/notes",
            "Town_DWC_Save_1",
            "{broken",
            new DateTime(
                2026,
                12,
                22,
                10,
                0,
                0
            )
        );

        Assert.Equal(
            "{broken",
            File.ReadAllText(path)
        );
        Assert.Equal(
            "my.mod_notes",
            Path.GetFileName(Path.GetDirectoryName(path))
        );
        Assert.Contains(
            "Town_DWC_Save_1",
            Path.GetFileName(path)
        );
    }

    [Fact]
    public void Keep_PrunesTheOldestFiles()
    {
        var store = new UnreadableDataStore(_root);
        var start = new DateTime(
            2026,
            12,
            22,
            10,
            0,
            0
        );
        string last = null;
        for (int i = 0; i < UnreadableDataStore.MaxFilesPerEntry + 5; i++)
        {
            last = store.Keep(
                "mod",
                "save",
                "x" + i,
                start.AddSeconds(i)
            );
        }

        string[] files = Directory.GetFiles(Path.GetDirectoryName(last));
        Assert.Equal(
            UnreadableDataStore.MaxFilesPerEntry,
            files.Length
        );
        Assert.Contains(
            last,
            files
        );
    }
}
