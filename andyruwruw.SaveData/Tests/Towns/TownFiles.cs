using System;
using System.IO;
using System.Text;
using GoGoTownMods.SaveData.Core.Towns;

namespace GoGoTownMods.Tests.SaveData.Towns;

/// <summary>
/// Saves folders of a host and a guest on disk, removed after the test.
/// </summary>
public abstract class TownFiles : IDisposable
{
    protected const string Profile = "{\"DirName\":\"Port Pepper\",\"DisplayName\":\"Port Pépper\",\"DataId\":{\"a\":1}}";

    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        "ggt-towns-" + Guid.NewGuid().ToString("N")
    );

    protected TownFiles()
    {
        Directory.CreateDirectory(GuestSaves);
    }

    public void Dispose()
    {
        Directory.Delete(
            _root,
            true
        );
    }

    protected string HostTown => Path.Combine(
        _root,
        "host",
        "Port Pepper"
    );

    protected string GuestSaves => Path.Combine(
        _root,
        "guest"
    );

    protected byte[] WriteSave(
        string name,
        int bodySize,
        int minutesOld
    )
    {
        byte[] save = FakeSave.Build(bodySize);
        File.SetLastWriteTimeUtc(
            FakeSave.WriteTemp(
                HostTown,
                save,
                name
            ),
            DateTime.UtcNow.AddMinutes(-minutesOld)
        );
        return save;
    }

    protected void WriteHostFile(
        string name,
        string text
    )
    {
        FakeSave.WriteTemp(
            HostTown,
            Encoding.UTF8.GetBytes(text),
            name
        );
    }

    internal TownPackage Town(int bodySize = 5000)
    {
        WriteSave(
            "DWC_Save_1.sav",
            bodySize,
            0
        );
        WriteHostFile(
            "DWC_Save_1.mods.dsv",
            "{\"mods\":1}"
        );
        WriteHostFile(
            "profile.json",
            Profile
        );
        return TownPackage.FromFolder(HostTown);
    }

    protected string GuestFile(
        string town,
        string name
    )
    {
        return File.ReadAllText(Path.Combine(
            GuestSaves,
            town,
            name
        ));
    }
}
