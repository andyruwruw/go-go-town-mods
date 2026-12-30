using System;
using System.Collections.Generic;
using System.IO;
using GoGoTownMods.SaveData.Core;
using Xunit;

namespace GoGoTownMods.Tests.SaveData;

public sealed class LoadedDataTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        "ggt-loaded-" + Guid.NewGuid().ToString("N")
    );

    private static SaveFingerprint FingerprintOf(byte[] save)
    {
        Assert.True(SaveFileLayout.TryParse(
            save,
            out SaveFileLayout layout
        ));
        return SaveFingerprint.Of(
            save,
            layout
        );
    }

    private static ModDataBlock Block(
        string data,
        SaveFingerprint boundTo
    )
    {
        var block = new ModDataBlock();
        block.Entries["mod.a"] = data;
        block.BindTo(boundTo);
        return block;
    }

    private static CompanionRecord Record(
        string data,
        byte[] save
    )
    {
        Assert.True(SaveFileLayout.TryParse(
            save,
            out SaveFileLayout layout
        ));
        return CompanionRecord.Create(
            layout.Meta(save),
            "DWC_Save_0.sav",
            new Dictionary<string, StoredEntry>
            {
                ["mod.a"] = new(
                    data,
                    "1.0.0"
                ),
            }
        );
    }

    private static CompanionFile Companion(params CompanionRecord[] records)
    {
        var file = new CompanionFile();
        file.Records.AddRange(records);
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
    public void Companion_MatchingHeader_IsUsedFirst()
    {
        byte[] save = FakeSave.Build();
        byte[] file = ModDataTrailer.Build(
            save,
            Block(
                "in-file",
                FingerprintOf(save)
            )
        );

        LoadedData data = LoadedData.Resolve(
            file,
            Companion(Record(
                "companion",
                save
            )),
            Companion(Record(
                "copy",
                save
            ))
        );

        Assert.Equal(
            "companion",
            data.For("mod.a")
        );
        Assert.Equal(
            LoadedData.FromCompanion,
            data.Source
        );
    }

    [Fact]
    public void Companion_ForAnotherSave_FallsBackToBlockInFile()
    {
        byte[] save = FakeSave.Build(meta: "{\"Date\":2}");
        byte[] file = ModDataTrailer.Build(
            save,
            Block(
                "in-file",
                FingerprintOf(save)
            )
        );

        LoadedData data = LoadedData.Resolve(
            file,
            Companion(Record(
                "other",
                FakeSave.Build(meta: "{\"Date\":1}")
            )),
            null
        );

        Assert.Equal(
            "in-file",
            data.For("mod.a")
        );
        Assert.Equal(
            LoadedData.FromSaveFile,
            data.Source
        );
    }

    [Fact]
    public void Companion_ForAnotherSave_FallsBackToConfigCopy()
    {
        byte[] save = FakeSave.Build(meta: "{\"Date\":2}");
        CompanionFile companion = Companion(Record(
            "other",
            FakeSave.Build(meta: "{\"Date\":1}")
        ));

        LoadedData data = LoadedData.Resolve(
            save,
            companion,
            Companion(Record(
                "config",
                save
            ))
        );

        Assert.Equal(
            "config",
            data.For("mod.a")
        );
        Assert.Equal(
            LoadedData.FromConfigFolder,
            data.Source
        );
    }

    [Fact]
    public void Companion_SecondRecord_IsUsedWhenNewestSaveNeverReachedDisk()
    {
        byte[] onDisk = FakeSave.Build(meta: "{\"Date\":1}");
        byte[] failedWrite = FakeSave.Build(meta: "{\"Date\":2}");

        LoadedData data = LoadedData.Resolve(
            onDisk,
            Companion(
                Record(
                    "newest",
                    failedWrite
                ),
                Record(
                    "previous",
                    onDisk
                )
            ),
            null
        );

        Assert.Equal(
            "previous",
            data.For("mod.a")
        );
    }

    [Fact]
    public void Companion_WithoutMatchingRecord_AndNothingElse_HasNoData()
    {
        byte[] save = FakeSave.Build(meta: "{\"Date\":3}");

        Assert.Equal(
            0,
            LoadedData.Resolve(
                save,
                Companion(Record(
                    "x",
                    FakeSave.Build(meta: "{\"Date\":4}")
                )),
                null
            ).Count
        );
    }

    [Fact]
    public void BlockInFile_IsUsed()
    {
        byte[] save = FakeSave.Build();
        byte[] file = ModDataTrailer.Build(
            save,
            Block(
                "in-file",
                FingerprintOf(save)
            )
        );

        LoadedData data = LoadedData.Resolve(
            file,
            null,
            Companion(Record(
                "copy",
                save
            ))
        );

        Assert.Equal(
            "in-file",
            data.For("mod.a")
        );
        Assert.Equal(
            LoadedData.FromSaveFile,
            data.Source
        );
    }

    [Fact]
    public void ConfigCopy_IsUsedOnlyForItsOwnSave()
    {
        byte[] save = FakeSave.Build(meta: "{\"Date\":2}");
        byte[] other = FakeSave.Build(meta: "{\"Date\":1}");

        LoadedData data = LoadedData.Resolve(
            save,
            null,
            Companion(Record(
                "copy",
                save
            ))
        );

        Assert.Equal(
            "copy",
            data.For("mod.a")
        );
        Assert.Equal(
            LoadedData.FromConfigFolder,
            data.Source
        );
        Assert.Null(LoadedData.Resolve(
            save,
            null,
            Companion(Record(
                "copy",
                other
            ))
        ).For("mod.a"));
    }

    [Fact]
    public void VanillaSaveWithoutBackup_HasNoData()
    {
        LoadedData data = LoadedData.Resolve(
            FakeSave.Build(),
            null,
            null
        );

        Assert.Equal(
            0,
            data.Count
        );
        Assert.Null(data.For("mod.a"));
    }

    [Fact]
    public void UnreadableFile_IsUnknown_NotEmpty()
    {
        Assert.False(LoadedData.Resolve(
            new byte[] { 1, 2, 3 },
            null,
            null
        ).IsKnown);
        Assert.False(LoadedData.Resolve(
            null,
            null,
            null
        ).IsKnown);
        Assert.True(LoadedData.Resolve(
            FakeSave.Build(),
            null,
            null
        ).IsKnown);
    }

    [Fact]
    public void UnknownLayoutAfterTheHeader_StillFindsCompanionAndConfigCopy()
    {
        byte[] save = FakeSave.Build();
        byte[] newerLayout = save.AsSpan(
            0,
            save.Length - 8
        ).ToArray();

        Assert.False(SaveFileLayout.TryParse(
            newerLayout,
            out _
        ));
        Assert.Equal(
            "companion",
            LoadedData.Resolve(
                newerLayout,
                Companion(Record(
                    "companion",
                    save
                )),
                null
            ).For("mod.a")
        );
        Assert.Equal(
            "copy",
            LoadedData.Resolve(
                newerLayout,
                null,
                Companion(Record(
                    "copy",
                    save
                ))
            ).For("mod.a")
        );
    }

    [Fact]
    public void UnknownMod_GetsNull()
    {
        byte[] save = FakeSave.Build();
        byte[] file = ModDataTrailer.Build(
            save,
            Block(
                "x",
                FingerprintOf(save)
            )
        );

        Assert.Null(LoadedData.Resolve(
            file,
            null,
            null
        ).For("mod.b"));
    }

    [Fact]
    public void BackupStore_RoundTripsAndDeletes()
    {
        var backups = new BackupStore(_root);
        CompanionRecord record = Record(
            "b",
            FakeSave.Build()
        );
        backups.Write(
            "Town",
            "DWC_Save_0.sav",
            Companion(record)
        );

        StoredEntry read = backups.Read(
            "Town",
            "DWC_Save_0.sav"
        ).Find(record.HeaderHash).Entries["mod.a"];
        Assert.Equal(
            "b",
            read.Data
        );
        Assert.Equal(
            "1.0.0",
            read.ModVersion
        );

        backups.Delete(
            "Town",
            "DWC_Save_0.sav"
        );
        Assert.Null(backups.Read(
            "Town",
            "DWC_Save_0.sav"
        ));
    }

    [Fact]
    public void BackupStore_ReadsCopiesFromOlderVersions()
    {
        var backups = new BackupStore(_root);
        byte[] save = FakeSave.Build();
        string path = backups.PathFor(
            "Town",
            "a.sav"
        );
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(
            path,
            Block(
                "old",
                FingerprintOf(save)
            ).ToJsonBytes()
        );

        LoadedData data = LoadedData.Resolve(
            save,
            null,
            backups.Read(
                "Town",
                "a.sav"
            )
        );

        Assert.Equal(
            "old",
            data.For("mod.a")
        );
        Assert.Null(data.Entries["mod.a"].ModVersion);
    }

    [Fact]
    public void BackupStore_PathIsSanitizedAndPerSave()
    {
        var backups = new BackupStore(_root);

        Assert.Equal(
            Path.Combine(
                _root,
                "My_Town",
                "DWC_Autosave_3.json"
            ),
            backups.PathFor(
                "My:Town",
                Path.Combine(
                    "x",
                    "DWC_Autosave_3.sav"
                )
            )
        );
        Assert.Contains(
            "unknown-town",
            backups.PathFor(
                " ",
                "a.sav"
            )
        );
        Assert.Throws<ArgumentException>(() => backups.PathFor(
            "Town",
            ""
        ));
    }

    [Fact]
    public void BackupStore_CorruptFile_ReadsAsNull()
    {
        var backups = new BackupStore(_root);
        string path = backups.PathFor(
            "Town",
            "a.sav"
        );
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(
            path,
            "{not json"
        );

        Assert.Null(backups.Read(
            "Town",
            "a.sav"
        ));
    }

    [Fact]
    public void ModDataBlock_UnknownVersion_IsRejected()
    {
        Assert.Null(ModDataBlock.FromJsonBytes("{\"Version\":99,\"HeaderHash\":\"A\"}"u8));
    }
}
