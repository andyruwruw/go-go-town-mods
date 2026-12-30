using System;
using GoGoTownMods.SaveData.Core.Towns;

namespace GoGoTownMods.Tests.SaveData.Towns;

/// <summary>
/// A guest's machine that only remembers which town it was given.
/// </summary>
internal sealed class FakeTownStore : ITownStore
{
    public bool HasRoom { get; set; } = true;

    public bool IsListed { get; set; } = true;

    public Exception Error { get; set; }

    public int Added { get; private set; }

    public TownPackage Town { get; private set; }

    public string Add(
        TownPackage town,
        out bool isListed
    )
    {
        if (Error != null)
        {
            throw Error;
        }

        Added++;
        Town = town;
        isListed = IsListed;
        return town.Folder;
    }
}
