using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors.Modules;
using Core.Actors.Permissions;
using Core.Couriers;
using GoGoTownMods.MoreServiceEmployees.Core;
using GoGoTownMods.SaveData;

namespace GoGoTownMods.MoreServiceEmployees.HoldOut;

/// <summary>
/// Takes the jobs in extra slots out of the game while it saves, without firing anyone. In the save, those workers were
/// never hired.
///
/// A courier who is driving during the save is still driving in it.
/// </summary>
public sealed class JobHoldOut
{
    /// <summary>
    /// The extra slots of all service buildings.
    /// </summary>
    private readonly ServiceSlotManager _slots;

    /// <summary>
    /// Remembers what is out, and puts it back after the save.
    /// </summary>
    private readonly SaveHoldOut _holdOut;

    /// <summary>
    /// Creates it for a set of extra slots.
    /// </summary>
    /// <param name="slots">The extra slots of all service buildings.</param>
    /// <param name="holdOut">The hold-out of the mod saved data.</param>
    public JobHoldOut(
        ServiceSlotManager slots,
        SaveHoldOut holdOut
    )
    {
        _slots = slots;
        _holdOut = holdOut;
    }

    /// <summary>
    /// Takes jobs out, each completely or not at all, and notes the orders of couriers on their assignments. Returns
    /// the assignments that would still end up in the save.
    /// </summary>
    /// <param name="assignments">The workers in extra slots.</param>
    public List<SlotAssignment> TakeOut(IReadOnlyList<SlotAssignment> assignments)
    {
        var failed = new List<SlotAssignment>();
        var couriers = new List<SlotAssignment>();
        foreach (SlotAssignment assignment in assignments)
        {
            bool courier = false;
            if (!_holdOut.TryTakeOutTogether(
                $"worker {assignment.WorkerId} at building {assignment.BuildingId}",
                () => courier = TakeOutJob(assignment)
            ))
            {
                failed.Add(assignment);
            }
            else if (courier)
            {
                couriers.Add(assignment);
            }
        }

        if (couriers.Count > 0 && !_holdOut.TryTakeOutTogether(
            $"the orders of {couriers.Count} extra couriers",
            () => TakeOutOrders(couriers.Select(courier => courier.WorkerId).ToList())
        ))
        {
            failed.AddRange(couriers);
        }

        return failed;
    }

    /// <summary>
    /// Takes out all of a job except the client's side of an order, and returns whether the worker is a courier.
    /// </summary>
    /// <param name="assignment">The worker's assignment.</param>
    private bool TakeOutJob(SlotAssignment assignment)
    {
        OwnerSlotDef definition = _slots.ExtraDefinitionFor(OwnerModule.Components.Get(assignment.BuildingId)?.Source);
        if (definition == null)
        {
            throw new InvalidOperationException("The job definition of its slot is missing.");
        }

        int workerId = assignment.WorkerId;
        bool courier = CourierComponent.Components.Has(workerId);
        assignment.Courier = courier ? CourierOrders.Capture(workerId) : null;

        TakeOut(HiddenSlot.TryFind(
            assignment.BuildingId,
            assignment.SlotGuid,
            workerId
        ));
        TakeOut(HiddenPermission.TryFind(
            workerId,
            definition.Value,
            assignment.BuildingId
        ));
        TakeOut(HiddenScheduleTally.TryFind(
            workerId,
            definition.InjectedSchedule
        ));
        if (courier)
        {
            TakeOut(HiddenScheduleDisabled.TryFind(workerId));
            TakeOut(HiddenVehicleReservation.TryFind(workerId));
            TakeOut(HiddenCourier.TryFind(workerId));
        }

        return courier;
    }

    /// <summary>
    /// Takes the orders of couriers out of the lists of their clients.
    /// </summary>
    /// <param name="couriers">The actor IDs of the couriers.</param>
    private void TakeOutOrders(IReadOnlyCollection<int> couriers)
    {
        var clients = new Il2CppSystem.Collections.Generic.List<int>();
        CourierClientModule.Components?.GetActors(clients);
        for (int i = 0; i < clients.Count; i++)
        {
            TakeOut(HiddenClientOrders.TryFind(
                clients[i],
                couriers
            ));
        }
    }

    /// <summary>
    /// Takes one record out, if there is one.
    /// </summary>
    /// <param name="state">The record, or null.</param>
    private void TakeOut(HiddenState state)
    {
        if (state != null)
        {
            _holdOut.TakeOut(
                state.Hide,
                state.Restore
            );
        }
    }
}
