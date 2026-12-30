using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using GoGoTownMods.SaveData.Core.Towns;
using Xunit;

namespace GoGoTownMods.Tests.SaveData.Towns;

/// <summary>
/// Writing an imported town: always a new one, always complete or not at all.
/// </summary>
public sealed class TownFolderTests : TownFiles
{
    [Fact]
    public void TheNewTown_HasTheHostsFilesUnchanged()
    {
        Assert.Equal(
            "Port Pepper",
            TownFolder.Create(
                GuestSaves,
                Town()
            )
        );

        string folder = Path.Combine(
            GuestSaves,
            "Port Pepper"
        );
        Assert.Equal(
            new[] { "DWC_Save_1.mods.dsv", "DWC_Save_1.sav", "profile.json" },
            Directory.GetFiles(folder).Select(Path.GetFileName).OrderBy(
                name => name,
                StringComparer.Ordinal
            )
        );
        Assert.All(
            Directory.GetFiles(folder),
            file => Assert.Equal(
                File.ReadAllBytes(Path.Combine(
                    HostTown,
                    Path.GetFileName(file)
                )),
                File.ReadAllBytes(file)
            )
        );
    }

    [Fact]
    public void AnExistingTown_IsNeverTouched()
    {
        TownPackage town = Town();
        Directory.CreateDirectory(Path.Combine(
            GuestSaves,
            "Port Pepper"
        ));
        File.WriteAllText(
            Path.Combine(
                GuestSaves,
                "Port Pepper",
                "DWC_Save_1.sav"
            ),
            "mine"
        );
        File.WriteAllText(
            Path.Combine(
                GuestSaves,
                "Port Pepper 2"
            ),
            "a file in the way"
        );

        Assert.Equal(
            "Port Pepper 3",
            TownFolder.Create(
                GuestSaves,
                town
            )
        );
        Assert.Equal(
            "Port Pepper 4",
            TownFolder.Create(
                GuestSaves,
                town
            )
        );

        Assert.Equal(
            "mine",
            GuestFile(
                "Port Pepper",
                "DWC_Save_1.sav"
            )
        );
        Assert.Single(Directory.GetFiles(Path.Combine(
            GuestSaves,
            "Port Pepper"
        )));
        JsonNode profile = JsonNode.Parse(GuestFile(
            "Port Pepper 3",
            "profile.json"
        ));
        Assert.Equal(
            "Port Pepper 3",
            profile["DirName"].GetValue<string>()
        );
        Assert.Equal(
            "Port Pépper 3",
            profile["DisplayName"].GetValue<string>()
        );
        Assert.Equal(
            "{\"a\":1}",
            profile["DataId"].ToJsonString()
        );
        Assert.Equal(
            town.Save,
            File.ReadAllBytes(Path.Combine(
                GuestSaves,
                "Port Pepper 3",
                "DWC_Save_1.sav"
            ))
        );
    }

    [Fact]
    public void AProfileThatNamesAnotherFolder_IsCorrected()
    {
        WriteSave(
            "DWC_Save_1.sav",
            100,
            0
        );
        WriteHostFile(
            "profile.json",
            "{\"DirName\":\"Old Name\",\"DisplayName\":\"Mine\"}"
        );

        TownFolder.Create(
            GuestSaves,
            TownPackage.FromFolder(HostTown)
        );

        Assert.Equal(
            "{\"DirName\":\"Port Pepper\",\"DisplayName\":\"Mine\"}",
            GuestFile(
                "Port Pepper",
                "profile.json"
            )
        );
    }

    [Fact]
    public void AProfileThatDoesNotNameItsFolder_IsNotGivenAName()
    {
        WriteSave(
            "DWC_Save_1.sav",
            100,
            0
        );
        WriteHostFile(
            "profile.json",
            "\uFEFF{\"DataId\":5}"
        );
        Directory.CreateDirectory(Path.Combine(
            GuestSaves,
            "Port Pepper"
        ));

        TownFolder.Create(
            GuestSaves,
            TownPackage.FromFolder(HostTown)
        );

        Assert.Equal(
            "{\"DataId\":5}",
            GuestFile(
                "Port Pepper 2",
                "profile.json"
            )
        );
    }

    [Fact]
    public void WhenSomethingFails_NothingIsLeft()
    {
        WriteSave(
            "DWC_Save_1.sav",
            100,
            0
        );
        WriteHostFile(
            "profile.json",
            "not json"
        );
        Directory.CreateDirectory(Path.Combine(
            GuestSaves,
            "Port Pepper"
        ));

        Assert.ThrowsAny<Exception>(() => TownFolder.Create(
            GuestSaves,
            TownPackage.FromFolder(HostTown)
        ));

        Assert.Equal(
            "Port Pepper",
            Path.GetFileName(Assert.Single(Directory.GetFileSystemEntries(GuestSaves)))
        );
    }
}
