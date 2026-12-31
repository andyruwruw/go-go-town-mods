using System.Collections.Generic;
using System.Linq;

namespace GoGoTownMods.MoreServiceEmployees.Core;

/// <summary>
/// Keeps stored assignments that can't return to the game yet, for example because this PC has fewer extra slots.
/// </summary>
public static class WaitingAssignments
{
    /// <summary>
    /// Returns the assignments to store: the current ones, and each waiting one whose worker and slot are still free.
    /// Waiting couriers lose their order, because the town has moved on since.
    /// </summary>
    /// <param name="current">The workers in extra slots now.</param>
    /// <param name="waiting">The stored assignments that are not back in the game yet.</param>
    public static List<SlotAssignment> Merge(
        IReadOnlyCollection<SlotAssignment> current,
        IEnumerable<SlotAssignment> waiting
    )
    {
        var result = new List<SlotAssignment>(current);
        result.AddRange(waiting
            .Where(old => !current.Any(now => now.WorkerId == old.WorkerId || (now.BuildingId == old.BuildingId && now.SlotGuid == old.SlotGuid)))
            .Select(old => new SlotAssignment(
                old.BuildingId,
                old.SlotGuid,
                old.WorkerId
            )));
        return result;
    }
}
