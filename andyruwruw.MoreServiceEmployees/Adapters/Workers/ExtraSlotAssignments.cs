using System;
using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Actors.Permissions;
using GoGoTownMods.MoreServiceEmployees.Core;
using GoGoTownMods.Shared;

namespace GoGoTownMods.MoreServiceEmployees;

/// <summary>
/// Reads, unassigns, and restores workers in extra slots through the game's own methods.
///
/// End every change to an <c>OwnerModule.Component</c> with <c>component.Commit(true)</c>, because it is a copy.
/// <c>Components.Commit(component)</c> fails through interop.
/// </summary>
public sealed class ExtraSlotAssignments
{
    /// <summary>
    /// The extra slots of all service buildings.
    /// </summary>
    private readonly ServiceSlotManager _slots;

    /// <summary>
    /// Creates it for a set of extra slots.
    /// </summary>
    /// <param name="slots">The extra slots of all service buildings.</param>
    public ExtraSlotAssignments(ServiceSlotManager slots)
    {
        _slots = slots;
    }

    /// <summary>
    /// Returns the actor IDs of all buildings with worker slots.
    /// </summary>
    private static List<int> Buildings()
    {
        var ids = new Il2CppSystem.Collections.Generic.List<int>();
        OwnerModule.Components?.GetActors(ids);
        var result = new List<int>(ids.Count);
        for (int i = 0; i < ids.Count; i++)
        {
            result.Add(ids[i]);
        }

        return result;
    }

    /// <summary>
    /// Whether a worker has the same kind of job in another building, for example because the town was played without
    /// this mod.
    /// </summary>
    /// <param name="workerId">The worker's actor ID.</param>
    /// <param name="buildingId">The actor ID of the building with the extra slot.</param>
    /// <param name="job">The job of the extra slot.</param>
    private static bool HasOtherJob(
        int workerId,
        int buildingId,
        OwnerSlotDef job
    )
    {
        PermissionsModule.Component worker = PermissionsModule.Components.Get(workerId);
        PermissionsCategory category = job?.Value?.Category;
        return category != null && worker.HasPermission(category) && !worker.HasPermission(buildingId);
    }

    /// <summary>
    /// Returns everyone who works in an extra slot now.
    /// </summary>
    public List<SlotAssignment> Snapshot()
    {
        var result = new List<SlotAssignment>();
        foreach (int buildingId in Buildings())
        {
            OwnerModule.Component component = OwnerModule.Components.Get(buildingId);
            foreach (int guid in _slots.ExtraGuidsFor(component?.Source))
            {
                if (component.GetActorAtSlot(
                    guid,
                    out int workerId
                ) && workerId > 0)
                {
                    result.Add(new SlotAssignment(
                        buildingId,
                        guid,
                        workerId
                    ));
                }
            }
        }

        return result;
    }

    /// <summary>
    /// Unassigns the workers in some slots of a building type, and returns how many there were.
    /// </summary>
    /// <param name="module">The slot module of the building type.</param>
    /// <param name="slotGuids">The GUIDs of the slots.</param>
    public int ClearSlots(
        OwnerModule module,
        IReadOnlyCollection<int> slotGuids
    )
    {
        int cleared = 0;
        foreach (int buildingId in Buildings())
        {
            OwnerModule.Component component = OwnerModule.Components.Get(buildingId);
            if (component?.Source == null || component.Source.Pointer != module.Pointer)
            {
                continue;
            }

            bool changed = false;
            foreach (int guid in slotGuids)
            {
                if (component.GetActorAtSlot(
                    guid,
                    out int workerId
                ) && workerId > 0)
                {
                    component.ClearActorAtSlot(guid);
                    changed = true;
                    cleared++;
                }
            }

            if (changed)
            {
                component.Commit(true);
            }
        }

        return cleared;
    }

    /// <summary>
    /// Unassigns workers, who drop what they carry and lose their orders. Returns the assignments that were removed.
    /// </summary>
    /// <param name="assignments">The workers to unassign.</param>
    public List<SlotAssignment> Unassign(IEnumerable<SlotAssignment> assignments)
    {
        var unassigned = new List<SlotAssignment>();
        foreach (SlotAssignment assignment in assignments)
        {
            try
            {
                OwnerModule.Component component = OwnerModule.Components.Get(assignment.BuildingId);
                component.ClearActorAtSlot(assignment.SlotGuid);
                component.Commit(true);
                assignment.Courier = null;
                unassigned.Add(assignment);
            }
            catch (Exception ex)
            {
                ModPlugin.Logger.LogError($"Could not unassign worker {assignment.WorkerId} at building {assignment.BuildingId}: {ex}");
            }
        }

        return unassigned;
    }

    /// <summary>
    /// Puts workers back in their extra slots and returns them. Assignments that can never return are dropped: the
    /// building or worker is gone, the slot is taken, or the worker was hired elsewhere.
    /// </summary>
    /// <param name="assignments">The assignments to restore.</param>
    /// <param name="waiting">
    /// Receives the assignments to try again later, because their slot doesn't exist now or an error came up.
    /// </param>
    public List<SlotAssignment> RestoreAll(
        IEnumerable<SlotAssignment> assignments,
        List<SlotAssignment> waiting
    )
    {
        var restored = new List<SlotAssignment>();
        foreach (SlotAssignment assignment in assignments)
        {
            try
            {
                if (IsWaitingForSlot(assignment))
                {
                    ModPlugin.Logger.LogInfo($"Worker {assignment.WorkerId} at building {assignment.BuildingId} waits: that extra slot does not exist with the current slot count.");
                    waiting.Add(assignment);
                }
                else if (TryRestore(assignment))
                {
                    restored.Add(assignment);
                }
            }
            catch (Exception ex)
            {
                ModPlugin.Logger.LogError($"Could not restore worker {assignment.WorkerId} at building {assignment.BuildingId}; the assignment stays stored: {ex}");
                waiting.Add(assignment);
            }
        }

        return restored;
    }

    /// <summary>
    /// Whether the building and the worker exist, but the extra slot doesn't.
    /// </summary>
    /// <param name="assignment">The stored assignment.</param>
    private bool IsWaitingForSlot(SlotAssignment assignment)
    {
        return OwnerModule.Components.Has(assignment.BuildingId)
            && PermissionsModule.Components.Has(assignment.WorkerId)
            && !_slots.IsExtraSlot(
                OwnerModule.Components.Get(assignment.BuildingId)?.Source,
                assignment.SlotGuid
            );
    }

    /// <summary>
    /// Puts a worker back in their extra slot, or returns false when they can't return.
    /// </summary>
    /// <param name="assignment">The stored assignment.</param>
    private bool TryRestore(SlotAssignment assignment)
    {
        if (!OwnerModule.Components.Has(assignment.BuildingId) || !PermissionsModule.Components.Has(assignment.WorkerId))
        {
            ModPlugin.Logger.LogWarning($"Skipped worker {assignment.WorkerId} at building {assignment.BuildingId}: building or worker no longer exists.");
            return false;
        }

        OwnerModule.Component component = OwnerModule.Components.Get(assignment.BuildingId);
        if (component.GetActorAtSlot(
            assignment.SlotGuid,
            out int existing
        ) && existing > 0)
        {
            return existing == assignment.WorkerId;
        }

        if (HasOtherJob(
            assignment.WorkerId,
            assignment.BuildingId,
            _slots.ExtraDefinitionFor(component.Source)
        ))
        {
            ModPlugin.Logger.LogWarning($"Skipped worker {assignment.WorkerId} at building {assignment.BuildingId}: hired somewhere else since this was stored.");
            return false;
        }

        component.AssignActorToSlot(
            assignment.WorkerId,
            assignment.SlotGuid,
            true,
            true,
            true
        );
        component.Commit(true);
        return true;
    }
}
