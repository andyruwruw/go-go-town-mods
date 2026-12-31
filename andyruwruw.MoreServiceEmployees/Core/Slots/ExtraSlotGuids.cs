using System.Collections.Generic;

namespace GoGoTownMods.MoreServiceEmployees.Core;

/// <summary>
/// Creates the GUIDs of extra slots. A building type always gets the same ones.
/// </summary>
public static class ExtraSlotGuids
{
    /// <summary>
    /// The first GUID of an extra slot. Never change it once the mod is released, because stored assignments use it.
    /// </summary>
    public const int Base = 0x4D530000;

    /// <summary>
    /// Returns the GUIDs for a number of extra slots, without those the building type uses itself. A higher count only
    /// adds more at the end.
    /// </summary>
    /// <param name="vanillaGuids">The GUIDs of the building type's own slots.</param>
    /// <param name="count">The number of extra slots.</param>
    public static List<int> Create(
        IReadOnlyCollection<int> vanillaGuids,
        int count
    )
    {
        var taken = new HashSet<int>(vanillaGuids);
        var result = new List<int>(count);
        int candidate = Base;
        while (result.Count < count)
        {
            if (taken.Add(candidate))
            {
                result.Add(candidate);
            }

            candidate++;
        }

        return result;
    }
}
