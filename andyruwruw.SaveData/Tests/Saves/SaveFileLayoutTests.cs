using System;
using System.IO;
using System.Text;
using GoGoTownMods.SaveData.Core;
using Xunit;

namespace GoGoTownMods.Tests.SaveData;

public class SaveFileLayoutTests
{
    [Fact]
    public void ValidSave_EndsAtFooter()
    {
        byte[] save = FakeSave.Build();

        Assert.True(SaveFileLayout.TryParse(
            save,
            out SaveFileLayout layout
        ));
        Assert.Equal(
            save.Length,
            layout.GameDataLength
        );
        Assert.Equal(
            109,
            layout.FormatVersion
        );
    }

    [Fact]
    public void Meta_IsTheJsonHeader()
    {
        byte[] save = FakeSave.Build(meta: "{\"Date\":42}");

        Assert.True(SaveFileLayout.TryParse(
            save,
            out SaveFileLayout layout
        ));
        Assert.Equal(
            "{\"Date\":42}",
            Encoding.UTF8.GetString(layout.Meta(save))
        );
    }

    [Fact]
    public void TrailingBytes_AreNotGameData()
    {
        byte[] save = FakeSave.Build();

        Assert.True(SaveFileLayout.TryParse(
            FakeSave.WithTail(
                save,
                500
            ),
            out SaveFileLayout layout
        ));
        Assert.Equal(
            save.Length,
            layout.GameDataLength
        );
    }

    [Fact]
    public void OldVersion_WithoutReleaseFields_Parses()
    {
        byte[] save = FakeSave.Build(version: 22);

        Assert.True(SaveFileLayout.TryParse(
            save,
            out SaveFileLayout layout
        ));
        Assert.Equal(
            save.Length,
            layout.GameDataLength
        );
    }

    [Fact]
    public void Header_FoundFromFirstBytesOnly()
    {
        byte[] save = FakeSave.Build(meta: "{\"Date\":42}");

        Assert.True(SaveFileLayout.TryParseHeader(
            save.AsSpan(
                0,
                20
            ),
            out int version,
            out int metaOffset,
            out int metaLength
        ));
        Assert.Equal(
            109,
            version
        );
        Assert.Equal(
            "{\"Date\":42}",
            Encoding.UTF8.GetString(
                save,
                metaOffset,
                metaLength
            )
        );
        Assert.True(SaveFileLayout.TryParse(
            save,
            out SaveFileLayout layout
        ));
        Assert.Equal(
            layout.MetaOffset,
            metaOffset
        );
        Assert.Equal(
            layout.MetaLength,
            metaLength
        );
    }

    [Fact]
    public void Header_WrongMagic_Fails()
    {
        byte[] save = FakeSave.Build();
        save[1] = (byte)'X';

        Assert.False(SaveFileLayout.TryParseHeader(
            save,
            out _,
            out _,
            out _
        ));
    }

    [Fact]
    public void WrongMagic_Fails()
    {
        byte[] save = FakeSave.Build();
        save[1] = (byte)'X';

        Assert.False(SaveFileLayout.TryParse(
            save,
            out _
        ));
    }

    [Fact]
    public void Truncated_Fails()
    {
        byte[] save = FakeSave.Build();

        Assert.False(SaveFileLayout.TryParse(
            save.AsSpan(
                0,
                save.Length - 1
            ),
            out _
        ));
    }

    [Fact]
    public void MissingFooter_Fails()
    {
        byte[] save = FakeSave.Build();
        save[^1] = (byte)'X';

        Assert.False(SaveFileLayout.TryParse(
            save,
            out _
        ));
    }

    [Fact]
    public void NegativeBodyLength_Fails()
    {
        byte[] save = FakeSave.Build(bodySize: 0);
        int bodyLengthOffset = save.Length - 4 - 4;
        BitConverter.GetBytes(-5).CopyTo(
            save,
            bodyLengthOffset
        );

        Assert.False(SaveFileLayout.TryParse(
            save,
            out _
        ));
    }

    [Fact]
    public void Empty_Fails()
    {
        Assert.False(SaveFileLayout.TryParse(
            Array.Empty<byte>(),
            out _
        ));
    }

    [Fact]
    public void LongBuildString_UsesSevenBitLength()
    {
        byte[] save = FakeSave.Build(build: new string(
            'v',
            300
        ));

        Assert.True(SaveFileLayout.TryParse(
            save,
            out SaveFileLayout layout
        ));
        Assert.Equal(
            save.Length,
            layout.GameDataLength
        );
    }

    [Fact]
    public void RealSavesOnThisMachine_ParseAndHeaderHashMatches()
    {
        string saves = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "AppData",
            "LocalLow",
            "Prideful Sloth",
            "Go-Go Town!",
            "Saves"
        );
        if (!Directory.Exists(saves))
        {
            return;
        }

        foreach (string file in Directory.GetFiles(
            saves,
            "*.sav",
            SearchOption.AllDirectories
        ))
        {
            byte[] bytes = SaveFileStore.ReadShared(file);
            Assert.True(
                SaveFileLayout.TryParse(
                    bytes,
                    out SaveFileLayout layout
                ),
                file
            );
            Assert.True(
                layout.GameDataLength <= bytes.Length,
                file
            );
            Assert.StartsWith(
                "{\"Date\":",
                Encoding.UTF8.GetString(layout.Meta(bytes))
            );
            if (SaveFileStore.TryReadHeaderHash(
                file,
                out string hash
            ))
            {
                Assert.Equal(
                    SaveFingerprint.Of(
                        bytes,
                        layout
                    ).HeaderHash,
                    hash
                );
            }
        }
    }
}
