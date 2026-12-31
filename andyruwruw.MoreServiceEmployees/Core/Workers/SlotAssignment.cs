namespace GoGoTownMods.MoreServiceEmployees.Core;

/// <summary>
/// A worker in an extra slot, as it is stored in the mod saved data.
/// </summary>
public sealed class SlotAssignment
{
    /// <summary>
    /// Creates an empty one for the serializer.
    /// </summary>
    public SlotAssignment()
    {
    }

    /// <summary>
    /// Creates an assignment without an order.
    /// </summary>
    /// <param name="buildingId">The building's actor ID.</param>
    /// <param name="slotGuid">The GUID of the extra slot.</param>
    /// <param name="workerId">The worker's actor ID.</param>
    public SlotAssignment(
        int buildingId,
        int slotGuid,
        int workerId
    )
    {
        BuildingId = buildingId;
        SlotGuid = slotGuid;
        WorkerId = workerId;
    }

    /// <summary>
    /// The building's actor ID.
    /// </summary>
    public int BuildingId { get; set; }

    /// <summary>
    /// The GUID of the extra slot.
    /// </summary>
    public int SlotGuid { get; set; }

    /// <summary>
    /// The worker's actor ID.
    /// </summary>
    public int WorkerId { get; set; }

    /// <summary>
    /// The order the worker was on during the save, or null when they had none.
    /// </summary>
    public CourierWork Courier { get; set; }
}
