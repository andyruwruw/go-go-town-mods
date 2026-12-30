using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using GoGoTownMods.SaveData.Core.Towns;
using Xunit;

namespace GoGoTownMods.Tests.SaveData.Towns;

/// <summary>
/// Reading a town from the host's disk, and what a guest accepts.
/// </summary>
public sealed class TownPackageTests : TownFiles
{
    private static byte[] Forge(
        string folder,
        string saveName,
        byte[] save,
        string profile = "{}"
    )
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(folder);
        writer.Write(saveName);
        writer.Write(save.Length);
        writer.Write(save);
        writer.Write(0);
        writer.Write(Encoding.UTF8.GetByteCount(profile));
        writer.Write(Encoding.UTF8.GetBytes(profile));
        byte[] rest = stream.ToArray();
        var bytes = new byte[32 + rest.Length];
        SHA256.HashData(rest).CopyTo(
            bytes,
            0
        );
        rest.CopyTo(
            bytes,
            32
        );
        return bytes;
    }

    [Fact]
    public void ATown_ArrivesExactlyAsItWas()
    {
        TownPackage sent = Town();

        TownPackage read = TownPackage.FromBytes(sent.ToBytes());

        Assert.Equal(
            ("Port Pepper", "DWC_Save_1.sav"),
            (read.Folder, read.SaveName)
        );
        Assert.Equal(
            File.ReadAllBytes(Path.Combine(
                HostTown,
                "DWC_Save_1.sav"
            )),
            read.Save
        );
        Assert.Equal(
            "{\"mods\":1}",
            Encoding.UTF8.GetString(read.ModData)
        );
        Assert.Equal(
            Profile,
            Encoding.UTF8.GetString(read.Profile)
        );
    }

    [Fact]
    public void TheNewestSave_IsTaken_WhateverItsKind()
    {
        WriteHostFile(
            "profile.json",
            Profile
        );
        WriteSave(
            "DWC_Save_0.sav",
            100,
            30
        );
        WriteSave(
            "DWC_Autosave_7.sav",
            200,
            5
        );
        WriteSave(
            "DWC_Save_2.sav",
            300,
            90
        );

        Assert.Equal(
            "DWC_Autosave_7.sav",
            TownPackage.FromFolder(HostTown).SaveName
        );
    }

    [Fact]
    public void AHalfWrittenSave_IsPassedOver()
    {
        WriteHostFile(
            "profile.json",
            Profile
        );
        WriteSave(
            "DWC_Save_0.sav",
            100,
            30
        );
        byte[] whole = FakeSave.Build(400);
        FakeSave.WriteTemp(
            HostTown,
            whole.AsSpan(
                0,
                whole.Length - 50
            ).ToArray(),
            "DWC_Save_1.sav"
        );

        Assert.Equal(
            "DWC_Save_0.sav",
            TownPackage.FromFolder(HostTown).SaveName
        );
    }

    [Fact]
    public void WithoutModData_NothingIsMadeUp()
    {
        WriteHostFile(
            "profile.json",
            Profile
        );
        WriteSave(
            "DWC_Save_0.sav",
            100,
            0
        );

        Assert.Empty(TownPackage.FromBytes(TownPackage.FromFolder(HostTown).ToBytes()).ModData);
    }

    [Fact]
    public void ATownThatWasNeverSaved_IsNull()
    {
        Assert.Null(TownPackage.FromFolder(HostTown));
        WriteHostFile(
            "profile.json",
            Profile
        );

        Assert.Null(TownPackage.FromFolder(HostTown));
    }

    [Fact]
    public void AnyChangedByte_IsNoticed()
    {
        byte[] sent = Town(200).ToBytes();
        for (int i = 0; i < sent.Length; i++)
        {
            var damaged = (byte[])sent.Clone();
            damaged[i] ^= 1;
            Assert.Null(TownPackage.FromBytes(damaged));
        }

        Assert.Null(TownPackage.FromBytes(sent.AsSpan(
            0,
            10
        ).ToArray()));
        Assert.NotNull(TownPackage.FromBytes(sent));
    }

    [Theory]
    [InlineData("..", "DWC_Save_1.sav")]
    [InlineData("", "DWC_Save_1.sav")]
    [InlineData("../Startup", "DWC_Save_1.sav")]
    [InlineData("C:\\Windows", "DWC_Save_1.sav")]
    [InlineData("Port Pepper ", "DWC_Save_1.sav")]
    [InlineData("Port\nPepper", "DWC_Save_1.sav")]
    [InlineData("Port Pepper", "../../evil.sav")]
    [InlineData("Port Pepper", "..\\evil.sav")]
    [InlineData("Port Pepper", "evil.dll")]
    [InlineData("Port Pepper", ".sav")]
    public void NamesThatPointElsewhere_AreRefused(
        string folder,
        string saveName
    )
    {
        Assert.Null(TownPackage.FromBytes(Forge(
            folder,
            saveName,
            FakeSave.Build()
        )));
        Assert.NotNull(TownPackage.FromBytes(Forge(
            "Port Pepper",
            "DWC_Save_1.sav",
            FakeSave.Build()
        )));
    }

    [Fact]
    public void AFileThatIsNoSave_IsRefused()
    {
        Assert.Null(TownPackage.FromBytes(Forge(
            "Port Pepper",
            "DWC_Save_1.sav",
            new byte[300]
        )));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ cut off")]
    [InlineData("[1]")]
    [InlineData("null")]
    public void AProfileTheGameCannotRead_IsRefused(string profile)
    {
        Assert.Null(TownPackage.FromBytes(Forge(
            "Port Pepper",
            "DWC_Save_1.sav",
            FakeSave.Build(),
            profile
        )));
    }
}
