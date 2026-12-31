using Core.Actors.Schedules;
using GoGoTownMods.MoreServiceEmployees.Core;
using Il2CppSystem.Collections.Generic;

namespace GoGoTownMods.MoreServiceEmployees.HoldOut;

/// <summary>
/// The work schedule a job adds to a worker. The game counts how many jobs add the same one.
/// </summary>
public sealed class HiddenScheduleTally : HiddenState
{
    /// <summary>
    /// The schedules added to the worker, each with its count.
    /// </summary>
    private readonly Dictionary<ActorSchedule, int> _tally;

    /// <summary>
    /// The work schedule of the job.
    /// </summary>
    private readonly ActorSchedule _schedule;

    /// <summary>
    /// The count from before the save.
    /// </summary>
    private readonly int _count;

    /// <summary>
    /// Creates the record.
    /// </summary>
    /// <param name="tally">The schedules added to the worker, each with its count.</param>
    /// <param name="schedule">The work schedule of the job.</param>
    /// <param name="count">Its count.</param>
    private HiddenScheduleTally(
        Dictionary<ActorSchedule, int> tally,
        ActorSchedule schedule,
        int count
    )
    {
        _tally = tally;
        _schedule = schedule;
        _count = count;
    }

    /// <summary>
    /// Finds the work schedule of a job, or returns null when the worker doesn't have it.
    /// </summary>
    /// <param name="workerId">The worker's actor ID.</param>
    /// <param name="schedule">The work schedule of the job.</param>
    public static HiddenScheduleTally TryFind(
        int workerId,
        ActorSchedule schedule
    )
    {
        if (schedule == null || !ActorSchedule.Components.Has(workerId))
        {
            return null;
        }

        Dictionary<ActorSchedule, int> tally = ActorSchedule.Components.Get(workerId)?.InjectedSchedules;
        if (tally == null || !tally.TryGetValue(
            schedule,
            out int count
        ))
        {
            return null;
        }

        return new HiddenScheduleTally(
            tally,
            schedule,
            count
        );
    }

    /// <summary>
    /// Sets the count from before the save.
    /// </summary>
    public override void Restore()
    {
        _tally[_schedule] = _count;
    }

    /// <summary>
    /// Lowers the count by one, and removes the schedule at zero, like the game does.
    /// </summary>
    public override void Hide()
    {
        if (_count <= 1)
        {
            _tally.Remove(_schedule);
        }
        else
        {
            _tally[_schedule] = _count - 1;
        }
    }
}
