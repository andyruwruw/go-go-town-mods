using System;
using System.IO;
using GoGoTownMods.SaveData.Core;
using Xunit;

namespace GoGoTownMods.Tests.SaveData;

public sealed class SaveFileStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        "ggt-store-" + Guid.NewGuid().ToString("N")
    );

    private static string HeaderHashOf(byte[] save)
    {
        Assert.True(SaveFileLayout.TryParse(
            save,
            out SaveFileLayout layout
        ));
        return SaveFingerprint.Of(
            save,
            layout
        ).HeaderHash;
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
    public void TryReadHeaderHash_MatchesFingerprintOfWholeFile()
    {
        byte[] save = FakeSave.Build(bodySize: 20000);
        string path = FakeSave.WriteTemp(
            _root,
            save
        );

        Assert.True(SaveFileStore.TryReadHeaderHash(
            path,
            out string hash
        ));
        Assert.Equal(
            HeaderHashOf(save),
            hash
        );
    }

    [Fact]
    public void TryReadHeaderHash_HeaderLongerThanProbe_StillMatches()
    {
        byte[] save = FakeSave.Build(meta: "{\"Date\":7,\"Pad\":\"" + new string(
            'p',
            9000
        ) + "\"}");
        string path = FakeSave.WriteTemp(
            _root,
            save
        );

        Assert.True(SaveFileStore.TryReadHeaderHash(
            path,
            out string hash
        ));
        Assert.Equal(
            HeaderHashOf(save),
            hash
        );
    }

    [Fact]
    public void TryReadHeaderHash_PartiallyWrittenSave_ReadsHeader()
    {
        byte[] save = FakeSave.Build();
        Assert.True(SaveFileLayout.TryParseHeader(
            save,
            out _,
            out int metaOffset,
            out int metaLength
        ));
        string path = FakeSave.WriteTemp(
            _root,
            save.AsSpan(
                0,
                metaOffset + metaLength
            ).ToArray()
        );

        Assert.True(SaveFileStore.TryReadHeaderHash(
            path,
            out string hash
        ));
        Assert.Equal(
            HeaderHashOf(save),
            hash
        );
    }

    [Fact]
    public void TryReadHeaderHash_WorksWhileGameHoldsFileOpen()
    {
        byte[] save = FakeSave.Build();
        string path = FakeSave.WriteTemp(
            _root,
            save
        );

        using var game = new FileStream(
            path,
            FileMode.OpenOrCreate,
            FileAccess.ReadWrite,
            FileShare.Read
        );

        Assert.True(SaveFileStore.TryReadHeaderHash(
            path,
            out string hash
        ));
        Assert.Equal(
            HeaderHashOf(save),
            hash
        );
    }

    [Fact]
    public void TryReadHeaderHash_MissingOrJunk_ReturnsFalse()
    {
        string junk = FakeSave.WriteTemp(
            _root,
            new byte[] { 1, 2, 3 },
            "junk.sav"
        );
        string truncated = FakeSave.WriteTemp(
            _root,
            FakeSave.Build().AsSpan(
                0,
                12
            ).ToArray(),
            "short.sav"
        );

        Assert.False(SaveFileStore.TryReadHeaderHash(
            Path.Combine(
                _root,
                "none.sav"
            ),
            out _
        ));
        Assert.False(SaveFileStore.TryReadHeaderHash(
            junk,
            out _
        ));
        Assert.False(SaveFileStore.TryReadHeaderHash(
            truncated,
            out _
        ));
    }

    [Fact]
    public void ReadShared_WorksWhileGameHoldsFileOpen()
    {
        byte[] save = FakeSave.Build();
        string path = FakeSave.WriteTemp(
            _root,
            save
        );

        using var game = new FileStream(
            path,
            FileMode.OpenOrCreate,
            FileAccess.ReadWrite,
            FileShare.Read
        );

        Assert.Equal(
            save,
            SaveFileStore.ReadShared(path)
        );
    }

    [Fact]
    public void ReadShared_DoesNotBlockGameFromOpening()
    {
        byte[] save = FakeSave.Build();
        string path = FakeSave.WriteTemp(
            _root,
            save
        );

        SaveFileStore.ReadShared(path);
        using var game = new FileStream(
            path,
            FileMode.OpenOrCreate,
            FileAccess.ReadWrite,
            FileShare.Read
        );

        Assert.True(game.CanWrite);
    }

    [Fact]
    public void DeleteStrayTempFiles_RemovesOnlyOurTempFiles()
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
            "DWC_Save_0.sav" + SaveFileStore.TempSuffix
        );
        FakeSave.WriteTemp(
            town,
            new byte[] { 1 },
            "other.tmp"
        );

        Assert.Equal(
            1,
            SaveFileStore.DeleteStrayTempFiles(_root)
        );
        Assert.True(File.Exists(Path.Combine(
            town,
            "DWC_Save_0.sav"
        )));
        Assert.True(File.Exists(Path.Combine(
            town,
            "other.tmp"
        )));
    }

    [Fact]
    public void TempSuffix_IsNotASaveExtension()
    {
        Assert.False(("DWC_Save_0.sav" + SaveFileStore.TempSuffix).EndsWith(
            ".sav",
            StringComparison.OrdinalIgnoreCase
        ));
    }
}
