using Core.Actors.Modules;
using GoGoTownMods.MoreServiceEmployees.Core;

namespace GoGoTownMods.MoreServiceEmployees.HoldOut;

/// <summary>
/// The flag that turns off a courier's normal schedule while they have an order.
/// </summary>
public sealed class HiddenScheduleDisabled : HiddenState
{
    /// <summary>
    /// The worker's actor ID.
    /// </summary>
    private readonly int _workerId;

    /// <summary>
    /// Creates the record.
    /// </summary>
    /// <param name="workerId">The worker's actor ID.</param>
    private HiddenScheduleDisabled(int workerId)
    {
        _workerId = workerId;
    }

    /// <summary>
    /// Finds a worker's flag, or returns null when their schedule is on.
    /// </summary>
    /// <param name="workerId">The worker's actor ID.</param>
    public static HiddenScheduleDisabled TryFind(int workerId)
    {
        return ScheduleModule.Components.Has(workerId) && ScheduleModule.Components.Get(workerId)?.Disabled == true
            ? new HiddenScheduleDisabled(workerId)
            : null;
    }

    /// <summary>
    /// Turns the schedule on, like the game does when it fires a courier.
    /// </summary>
    public override void Hide()
    {
        SetDisabled(false);
    }

    /// <summary>
    /// Turns the schedule off again.
    /// </summary>
    public override void Restore()
    {
        if (ScheduleModule.Components.Has(_workerId))
        {
            SetDisabled(true);
        }
    }

    /// <summary>
    /// Turns the schedule on or off without notifying the game.
    /// </summary>
    /// <param name="disabled">True to turn it off.</param>
    private void SetDisabled(bool disabled)
    {
        ScheduleModule.Component schedule = ScheduleModule.Components.Get(_workerId);
        schedule.Disabled = disabled;
        schedule.Commit(false);
    }
}
