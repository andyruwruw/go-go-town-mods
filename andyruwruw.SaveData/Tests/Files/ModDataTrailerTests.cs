using System;
using System.Text;
using GoGoTownMods.SaveData.Core;
using Xunit;

namespace GoGoTownMods.Tests.SaveData;

public class ModDataTrailerTests
{
    private static ModDataBlock BlockFor(
        byte[] save,
        string data = "payload"
    )
    {
        Assert.True(SaveFileLayout.TryParse(
            save,
            out SaveFileLayout layout
        ));
        var block = new ModDataBlock();
        block.Entries["mod.a"] = data;
        block.BindTo(SaveFingerprint.Of(
            save,
            layout
        ));
        return block;
    }

    private static bool TryRead(
        byte[] file,
        out ModDataBlock block
    )
    {
        block = null;
        return SaveFileLayout.TryParse(
            file,
            out SaveFileLayout layout
        ) && ModDataTrailer.TryRead(
            file,
            layout,
            out block
        );
    }

    [Fact]
    public void Build_KeepsGameBytesUnchanged()
    {
        byte[] save = FakeSave.Build();

        byte[] withBlock = ModDataTrailer.Build(
            save,
            BlockFor(save)
        );

        Assert.True(withBlock.AsSpan(
            0,
            save.Length
        ).SequenceEqual(save));
    }

    [Fact]
    public void Build_GameStillParsesToSameEnd()
    {
        byte[] save = FakeSave.Build();

        byte[] withBlock = ModDataTrailer.Build(
            save,
            BlockFor(save)
        );

        Assert.True(SaveFileLayout.TryParse(
            withBlock,
            out SaveFileLayout layout
        ));
        Assert.Equal(
            save.Length,
            layout.GameDataLength
        );
    }

    [Fact]
    public void BuildThenRead_RoundTrips()
    {
        byte[] save = FakeSave.Build();

        Assert.True(TryRead(
            ModDataTrailer.Build(
                save,
                BlockFor(
                    save,
                    "hello"
                )
            ),
            out ModDataBlock read
        ));
        Assert.Equal(
            "hello",
            read.Entries["mod.a"]
        );
    }

    [Fact]
    public void Read_VanillaSave_ReturnsFalse()
    {
        Assert.False(TryRead(
            FakeSave.Build(),
            out _
        ));
    }

    [Fact]
    public void Read_GameLeftoverBytes_ReturnsFalse()
    {
        Assert.False(TryRead(
            FakeSave.WithTail(
                FakeSave.Build(),
                618
            ),
            out _
        ));
    }

    [Fact]
    public void Read_CorruptedPayload_ReturnsFalse()
    {
        byte[] save = FakeSave.Build();
        byte[] withBlock = ModDataTrailer.Build(
            save,
            BlockFor(save)
        );
        withBlock[save.Length + 3] ^= 0xFF;

        Assert.False(TryRead(
            withBlock,
            out _
        ));
    }

    [Fact]
    public void Read_StaleBlockAfterShorterVanillaOverwrite_ReturnsFalse()
    {
        byte[] older = FakeSave.Build(
            bodySize: 400,
            meta: "{\"Date\":1}"
        );
        byte[] olderWithBlock = ModDataTrailer.Build(
            older,
            BlockFor(older)
        );
        byte[] newer = FakeSave.Build(
            bodySize: 100,
            meta: "{\"Date\":2}"
        );

        byte[] onDisk = FakeSave.OverwriteInPlace(
            olderWithBlock,
            newer
        );

        Assert.False(TryRead(
            onDisk,
            out _
        ));
    }

    [Fact]
    public void Read_StaleBlockAfterSameLengthVanillaOverwrite_ReturnsFalse()
    {
        byte[] older = FakeSave.Build(meta: "{\"Date\":1}");
        byte[] olderWithBlock = ModDataTrailer.Build(
            older,
            BlockFor(older)
        );
        byte[] newer = FakeSave.Build(meta: "{\"Date\":2}");
        Assert.Equal(
            older.Length,
            newer.Length
        );

        byte[] onDisk = FakeSave.OverwriteInPlace(
            olderWithBlock,
            newer
        );

        Assert.False(TryRead(
            onDisk,
            out _
        ));
    }

    [Fact]
    public void Read_SameHeaderDifferentBody_ReturnsFalse()
    {
        byte[] save = FakeSave.Build();
        byte[] withBlock = ModDataTrailer.Build(
            save,
            BlockFor(save)
        );
        withBlock[save.Length - 10] ^= 0x01;

        Assert.False(TryRead(
            withBlock,
            out _
        ));
    }

    [Fact]
    public void Read_HeaderOnlyBinding_IsNotAcceptedInFile()
    {
        byte[] save = FakeSave.Build();
        Assert.True(SaveFileLayout.TryParse(
            save,
            out SaveFileLayout layout
        ));
        var block = new ModDataBlock
        {
            HeaderHash = SaveFingerprint.Of(
                save,
                layout
            ).HeaderHash,
        };
        block.Entries["mod.a"] = "x";

        Assert.False(TryRead(
            ModDataTrailer.Build(
                save,
                block
            ),
            out _
        ));
    }

    [Fact]
    public void Read_InvalidJsonWithValidCrc_ReturnsFalse()
    {
        byte[] save = FakeSave.Build();
        byte[] payload = Encoding.UTF8.GetBytes("not json");
        var file = new byte[save.Length + payload.Length + ModDataTrailer.Overhead];
        save.CopyTo(
            file,
            0
        );
        payload.CopyTo(
            file,
            save.Length
        );
        BitConverter.GetBytes(payload.Length).CopyTo(
            file,
            save.Length + payload.Length
        );
        BitConverter.GetBytes(Crc32.Compute(payload)).CopyTo(
            file,
            save.Length + payload.Length + 4
        );
        ModDataTrailer.Magic.CopyTo(
            file,
            save.Length + payload.Length + 8
        );

        Assert.False(TryRead(
            file,
            out _
        ));
    }

    [Fact]
    public void Crc32_MatchesKnownValue()
    {
        Assert.Equal(
            0xCBF43926u,
            Crc32.Compute(Encoding.ASCII.GetBytes("123456789"))
        );
    }
}
