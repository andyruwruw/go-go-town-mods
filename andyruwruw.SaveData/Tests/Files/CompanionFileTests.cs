using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using GoGoTownMods.SaveData.Core;
using Xunit;

namespace GoGoTownMods.Tests.SaveData;

public class CompanionFileTests
{
    private const string Typed = "{\"SaveDataEntry\":1,\"Version\":1,\"Value\":{\"Count\":3}}";

    private static CompanionRecord Record(
        string data,
        long date
    )
    {
        byte[] meta = Encoding.UTF8.GetBytes("{\"Date\":" + date + ",\"Day\":3}");
        return CompanionRecord.Create(
            meta,
            "DWC_Save_1.sav",
            new Dictionary<string, StoredEntry>
            {
                ["mod.a"] = new(
                    data,
                    "1.0.0"
                ),
            }
        );
    }

    private static CompanionFile With(params CompanionRecord[] records)
    {
        var file = new CompanionFile();
        file.Records.AddRange(records);
        return file;
    }

    private static CompanionFile WithEntries(Dictionary<string, StoredEntry> entries)
    {
        CompanionFile file = With(CompanionRecord.Create(
            "{\"Date\":1}"u8,
            "DWC_Save_1.sav",
            entries
        ));
        file.SaveDataVersion = "1.2.3";
        return file;
    }

    [Fact]
    public void Record_HashesHeaderAndReadsDate()
    {
        CompanionRecord record = Record(
            "x",
            134423816001339278
        );

        Assert.Equal(
            SaveFingerprint.Hash(Encoding.UTF8.GetBytes("{\"Date\":134423816001339278,\"Day\":3}")),
            record.HeaderHash
        );
        Assert.Equal(
            134423816001339278,
            record.DateTicks
        );
        Assert.Equal(
            "DWC_Save_1.sav",
            record.SaveFile
        );
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{\"Date\":\"today\"}")]
    [InlineData("{\"Date\":null}")]
    [InlineData("[]")]
    public void Record_UnreadableHeader_HasNoDate(string header)
    {
        CompanionRecord record = CompanionRecord.Create(
            Encoding.UTF8.GetBytes(header),
            "a.sav",
            new Dictionary<string, StoredEntry>()
        );

        Assert.Equal(
            0,
            record.DateTicks
        );
        Assert.False(string.IsNullOrEmpty(record.HeaderHash));
    }

    [Fact]
    public void Codec_RoundTrips()
    {
        CompanionFile file = With(
            Record(
                "new",
                2
            ),
            Record(
                "old",
                1
            )
        );

        CompanionFile read = CompanionFile.FromJsonBytes(file.ToJsonBytes());

        Assert.Equal(
            2,
            read.Records.Count
        );
        Assert.Equal(
            "new",
            read.Records[0].Entries["mod.a"].Data
        );
        Assert.Equal(
            file.Records[1].HeaderHash,
            read.Records[1].HeaderHash
        );
        Assert.Equal(
            1,
            read.Records[1].DateTicks
        );
    }

    [Fact]
    public void Codec_RejectsJunkOtherFormatsAndVersions()
    {
        Assert.Null(CompanionFile.FromJsonBytes("{not json"u8));
        Assert.Null(CompanionFile.FromJsonBytes("{\"Format\":\"OTHER\",\"FormatVersion\":3,\"Records\":[]}"u8));
        Assert.Null(CompanionFile.FromJsonBytes("{\"Format\":\"GGT-MODDATA\",\"FormatVersion\":4,\"Records\":[]}"u8));
        Assert.Null(CompanionFile.FromJsonBytes("{\"Format\":\"GGT-MODDATA\",\"Version\":2,\"Records\":[]}"u8));
        Assert.Empty(CompanionFile.FromJsonBytes("{\"Format\":\"GGT-MODDATA\",\"FormatVersion\":3}"u8).Records);
    }

    [Fact]
    public void Codec_DropsRecordsWithoutHashAndKeepsAtMostTwo()
    {
        string json = "{\"Format\":\"GGT-MODDATA\",\"FormatVersion\":3,\"Records\":[{\"HeaderHash\":\"\"},{\"HeaderHash\":\"A\"},{\"HeaderHash\":\"B\"},{\"HeaderHash\":\"C\"}]}";

        CompanionFile read = CompanionFile.FromJsonBytes(Encoding.UTF8.GetBytes(json));

        Assert.Equal(
            new[] { "A", "B" },
            read.Records.ConvertAll(record => record.HeaderHash)
        );
        Assert.NotNull(read.Records[0].Entries);
    }

    [Fact]
    public void Layout_HasOurVersion_AndOneBlockPerMod()
    {
        CompanionFile file = WithEntries(new()
        {
            ["typed.mod"] = new(
                Typed,
                "2.0.0"
            ),
            ["raw.mod"] = new(
                "[1,2]",
                "0.9.1"
            ),
            ["typed.mod/filters"] = new(
                "x",
                "2.0.0"
            ),
        });

        JsonNode root = JsonNode.Parse(file.ToJsonBytes());
        JsonArray mods = root["Records"][0]["Mods"].AsArray();

        Assert.Equal(
            "1.2.3",
            (string)root["SaveDataVersion"]
        );
        Assert.Equal(
            3,
            (int)root["FormatVersion"]
        );
        Assert.Equal(
            2,
            mods.Count
        );
        Assert.Equal(
            "{\"ModId\":\"typed.mod\",\"ModVersion\":\"2.0.0\",\"Data\":{\"\":" + Typed + ",\"filters\":\"x\"}}",
            mods[0].ToJsonString()
        );
        Assert.Equal(
            "{\"ModId\":\"raw.mod\",\"ModVersion\":\"0.9.1\",\"Data\":{\"\":\"[1,2]\"}}",
            mods[1].ToJsonString()
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Layout_RoundTripsCompactAndIndented(bool indented)
    {
        CompanionFile file = WithEntries(new()
        {
            ["typed.mod"] = new(
                Typed,
                "2.0.0"
            ),
            ["typed.mod/older"] = new(
                "kept",
                "1.0.0"
            ),
            ["typed.mod/a/b"] = new(
                "slash",
                "2.0.0"
            ),
            ["old.mod"] = new(
                "no version",
                null
            ),
        });

        Dictionary<string, StoredEntry> read = CompanionFile.FromJsonBytes(file.ToJsonBytes(indented)).Records[0].Entries;

        Assert.Equal(
            4,
            read.Count
        );
        Assert.True(JsonNode.DeepEquals(
            JsonNode.Parse(Typed),
            JsonNode.Parse(read["typed.mod"].Data)
        ));
        Assert.Equal(
            "2.0.0",
            read["typed.mod"].ModVersion
        );
        Assert.Equal(
            "kept",
            read["typed.mod/older"].Data
        );
        Assert.Equal(
            "1.0.0",
            read["typed.mod/older"].ModVersion
        );
        Assert.Equal(
            "slash",
            read["typed.mod/a/b"].Data
        );
        Assert.Null(read["old.mod"].ModVersion);
    }

    [Fact]
    public void AFileSavedByAnEditorThatMarksUtf8_IsStillRead()
    {
        byte[] json = WithEntries(new()
        {
            ["a"] = new(
                "text",
                "1.0.0"
            ),
        }).ToJsonBytes(true);

        CompanionFile read = CompanionFile.FromJsonBytes(Encoding.UTF8.GetPreamble().Concat(json).ToArray());

        Assert.Equal(
            "text",
            read.Records[0].Entries["a"].Data
        );
    }

    [Fact]
    public void Find_MatchesHeaderHashOnly()
    {
        CompanionRecord record = Record(
            "x",
            5
        );
        CompanionFile file = With(record);

        Assert.Same(
            record,
            file.Find(record.HeaderHash)
        );
        Assert.Null(file.Find(Record(
            "x",
            6
        ).HeaderHash));
        Assert.Null(file.Find(null));
    }

    [Fact]
    public void Next_KeepsRecordForSaveOnDisk()
    {
        CompanionRecord onDisk = Record(
            "disk",
            1
        );
        CompanionRecord stale = Record(
            "stale",
            0
        );
        CompanionRecord newest = Record(
            "new",
            2
        );

        CompanionFile next = CompanionFile.Next(
            newest,
            With(
                stale,
                onDisk
            ),
            onDisk.HeaderHash
        );

        Assert.Equal(
            new[] { newest, onDisk },
            next.Records
        );
    }

    [Fact]
    public void Next_SaveOnDiskWithoutRecord_KeepsOnlyNewest()
    {
        CompanionRecord newest = Record(
            "new",
            2
        );

        CompanionFile next = CompanionFile.Next(
            newest,
            With(Record(
                "old",
                1
            )),
            Record(
                "vanilla",
                9
            ).HeaderHash
        );

        Assert.Equal(
            new[] { newest },
            next.Records
        );
    }

    [Fact]
    public void Next_UnreadableSaveOnDisk_KeepsNewestExistingRecord()
    {
        CompanionRecord previous = Record(
            "previous",
            1
        );
        CompanionRecord newest = Record(
            "new",
            2
        );

        CompanionFile next = CompanionFile.Next(
            newest,
            With(
                previous,
                Record(
                    "older",
                    0
                )
            ),
            null
        );

        Assert.Equal(
            new[] { newest, previous },
            next.Records
        );
    }

    [Fact]
    public void Next_SameHeaderAgain_IsNotDuplicated()
    {
        CompanionRecord first = Record(
            "first",
            1
        );
        CompanionRecord again = Record(
            "again",
            1
        );

        CompanionFile next = CompanionFile.Next(
            again,
            With(first),
            first.HeaderHash
        );

        Assert.Single(next.Records);
        Assert.Equal(
            "again",
            next.Records[0].Entries["mod.a"].Data
        );
    }

    [Fact]
    public void Next_NoExistingFile_HasOnlyNewest()
    {
        Assert.Single(CompanionFile.Next(
            Record(
                "new",
                2
            ),
            null,
            null
        ).Records);
    }
}
