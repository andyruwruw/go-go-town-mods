using Core.Actors.Modules;
using GoGoTownMods.MoreServiceEmployees.Core;
using Il2CppSystem.Collections.Generic;

namespace GoGoTownMods.MoreServiceEmployees.HoldOut;

/// <summary>
/// A worker's place in a building's slots.
/// </summary>
public sealed class HiddenSlot : HiddenState
{
    /// <summary>
    /// The GUID of the extra slot.
    /// </summary>
    private readonly int _slotGuid;

    /// <summary>
    /// The worker's actor ID.
    /// </summary>
    private readonly int _workerId;

    /// <summary>
    /// The workers of the building, by the GUID of their slot.
    /// </summary>
    private readonly Dictionary<int, int> _slots;

    /// <summary>
    /// Creates the record.
    /// </summary>
    /// <param name="slots">The workers of the building, by the GUID of their slot.</param>
    /// <param name="slotGuid">The GUID of the extra slot.</param>
    /// <param name="workerId">The worker's actor ID.</param>
    private HiddenSlot(
        Dictionary<int, int> slots,
        int slotGuid,
        int workerId
    )
    {
        _slots = slots;
        _slotGuid = slotGuid;
        _workerId = workerId;
    }

    /// <summary>
    /// Finds a worker's place, or returns null when they are not in that slot.
    /// </summary>
    /// <param name="buildingId">The building's actor ID.</param>
    /// <param name="slotGuid">The GUID of the extra slot.</param>
    /// <param name="workerId">The worker's actor ID.</param>
    public static HiddenSlot TryFind(
        int buildingId,
        int slotGuid,
        int workerId
    )
    {
        if (!OwnerModule.Components.Has(buildingId))
        {
            return null;
        }

        Dictionary<int, int> slots = OwnerModule.Components.Get(buildingId)?.m_managedSlots;
        if (slots == null || !slots.TryGetValue(
            slotGuid,
            out int current
        ) || current != workerId)
        {
            return null;
        }

        return new HiddenSlot(
            slots,
            slotGuid,
            workerId
        );
    }

    /// <summary>
    /// Puts the worker back in the slot.
    /// </summary>
    public override void Restore()
    {
        _slots[_slotGuid] = _workerId;
    }

    /// <summary>
    /// Empties the slot.
    /// </summary>
    public override void Hide()
    {
        _slots.Remove(_slotGuid);
    }
}
