using System;
using System.Collections.Generic;
using Core.Achievements;
using TypeCounts = Il2CppSystem.Collections.Generic.Dictionary<Core.Common.ScriptableObjectWithGUID, int>;

namespace GoGoTownMods.SaveData.Props;

/// <summary>
/// The game's counts for achievements, such as how often each type was built.
///
/// They are part of the game's save and refer to types by ID. The game counts props of mods too, so those counts are
/// taken out of every save and of what a guest gets.
/// </summary>
internal static class PropStats
{
    /// <summary>
    /// Takes the counts of types out for a moment, and returns a function that puts them back.
    /// </summary>
    /// <param name="types">The types.</param>
    public static Action TakeOut(IEnumerable<ModdedProp> types)
    {
        Il2CppSystem.Collections.Generic.Dictionary<AchievementStatUnlock.ECode, TypeCounts> stats =
            AchievementStats.Instance?.m_actorTypeStats;
        var taken = new List<(TypeCounts Counts, ModdedProp Modded, int Count)>();
        foreach (AchievementStatUnlock.ECode stat in Enum.GetValues<AchievementStatUnlock.ECode>())
        {
            if (stats == null || !stats.TryGetValue(
                stat,
                out TypeCounts counts
            ) || counts == null)
            {
                continue;
            }

            foreach (ModdedProp modded in types)
            {
                if (counts.TryGetValue(
                    modded.Type,
                    out int count
                ))
                {
                    taken.Add((counts, modded, count));
                }
            }
        }

        taken.ForEach(entry => entry.Counts.Remove(entry.Modded.Type));
        return () => taken.ForEach(entry => entry.Counts[entry.Modded.Type] = entry.Count);
    }
}
