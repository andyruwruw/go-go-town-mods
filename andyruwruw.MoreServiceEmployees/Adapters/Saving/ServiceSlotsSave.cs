using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.MoreServiceEmployees.Core;
using GoGoTownMods.MoreServiceEmployees.HoldOut;
using GoGoTownMods.SaveData;
using GoGoTownMods.Shared;

namespace GoGoTownMods.MoreServiceEmployees;

/// <summary>
/// Keeps extra slots out of the game's saves, and stores who works in them as mod saved data. Workers keep their cargo,
/// orders, and vehicles during a save.
/// </summary>
public sealed class ServiceSlotsSave
{
    /// <summary>
    /// The value of <see cref="_triedCount"/> right after loading.
    /// </summary>
    private const int NotTried = -1;

    /// <summary>
    /// The extra slots of all service buildings.
    /// </summary>
    private readonly ServiceSlotManager _slots;

    /// <summary>
    /// Hires and unassigns the workers in extra slots.
    /// </summary>
    private readonly ExtraSlotAssignments _assignments;

    /// <summary>
    /// Takes the jobs out of the game while it saves.
    /// </summary>
    private readonly JobHoldOut _jobs;

    /// <summary>
    /// Gives couriers their orders back after loading.
    /// </summary>
    private readonly CourierOrders _orders = new();

    /// <summary>
    /// The mod typed saved data, with one assignment per worker.
    /// </summary>
    private readonly SaveDataEntry<List<SlotAssignment>> _entry;

    /// <summary>
    /// Stored assignments that are not back in the game yet.
    /// </summary>
    private List<SlotAssignment> _waiting = new();

    /// <summary>
    /// Workers who were unassigned for the current save, to be hired again after it.
    /// </summary>
    private List<SlotAssignment> _letGo = new();

    /// <summary>
    /// The number of extra slots when the waiting assignments were last tried.
    /// </summary>
    private int _triedCount = NotTried;

    /// <summary>
    /// Opens the mod saved data.
    /// </summary>
    /// <param name="slots">The extra slots of all service buildings.</param>
    /// <param name="assignments">Hires and unassigns the workers in extra slots.</param>
    public ServiceSlotsSave(
        ServiceSlotManager slots,
        ExtraSlotAssignments assignments
    )
    {
        _slots = slots;
        _assignments = assignments;
        _entry = SaveDataApi.Open<List<SlotAssignment>>(PluginInfo.Guid);
        _jobs = new JobHoldOut(
            slots,
            _entry.HoldOut
        );
        _entry.Saving += OnSaving;
        _entry.Saved += OnSaved;
        _entry.Loaded += OnLoaded;
    }

    /// <summary>
    /// Closes the mod saved data.
    /// </summary>
    public void Close()
    {
        _entry.Saving -= OnSaving;
        _entry.Saved -= OnSaved;
        _entry.Loaded -= OnLoaded;
        SaveDataApi.Close(PluginInfo.Guid);
    }

    /// <summary>
    /// Restores waiting workers once the extra slots exist, and again when their number changes.
    /// </summary>
    public void TryRestorePending()
    {
        if (_waiting.Count == 0 || !_slots.IsDiscovered || _slots.CurrentCount == _triedCount)
        {
            return;
        }

        bool justLoaded = _triedCount == NotTried;
        _triedCount = _slots.CurrentCount;
        List<SlotAssignment> stored = _waiting;
        _waiting = new List<SlotAssignment>();
        List<SlotAssignment> restored = _assignments.RestoreAll(
            stored,
            _waiting
        );
        int resumed = justLoaded ? _orders.Resume(restored) : 0;
        ModPlugin.Logger.LogInfo($"Restored {restored.Count} of {stored.Count} stored extra-slot workers ({_waiting.Count} still waiting for a slot); {resumed} couriers resumed their orders.");
    }

    /// <summary>
    /// Stores who works in the extra slots and takes their jobs out, just before the game saves.
    /// </summary>
    /// <param name="previous">The assignments stored until now.</param>
    private void OnSaving(List<SlotAssignment> previous)
    {
        List<SlotAssignment> held = _assignments.Snapshot();
        _entry.Value = WaitingAssignments.Merge(
            held,
            _waiting
        );

        List<SlotAssignment> failed = _jobs.TakeOut(held);
        if (failed.Count > 0)
        {
            // Half a job must never reach the save. Let the game unassign these workers for real, with all
            // data back in place first because that runs game logic, and rehire them after the save.
            _entry.HoldOut.PutBack();
            _letGo = _assignments.Unassign(failed);
            ModPlugin.Logger.LogWarning($"Save: {_letGo.Count} extra-slot workers could not be hidden, so they are unassigned for this save and rehired after it. They drop what they carry.");
            held = held.Except(_letGo).ToList();
            failed = _jobs.TakeOut(held);
        }

        if (held.Count > failed.Count)
        {
            ModPlugin.Logger.LogInfo($"Save: keeping {held.Count - failed.Count} extra-slot workers out of the game's data without unassigning them ({_entry.HoldOut.Count} records).");
        }
    }

    /// <summary>
    /// Hires the workers again who had to be unassigned for the save.
    /// </summary>
    private void OnSaved()
    {
        if (_letGo.Count > 0)
        {
            List<SlotAssignment> rehire = _letGo;
            _letGo = new List<SlotAssignment>();
            _assignments.RestoreAll(
                rehire,
                _waiting
            );
        }
    }

    /// <summary>
    /// Restores the workers of the save that was loaded.
    /// </summary>
    /// <param name="loaded">The stored assignments.</param>
    private void OnLoaded(List<SlotAssignment> loaded)
    {
        _waiting = _entry.World == WorldLoadKind.SaveFile ? new List<SlotAssignment>(loaded) : new List<SlotAssignment>();
        _triedCount = NotTried;
        TryRestorePending();
    }
}
