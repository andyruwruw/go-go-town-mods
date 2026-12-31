using Core.Couriers;
using GoGoTownMods.MoreServiceEmployees.Core;

namespace GoGoTownMods.MoreServiceEmployees.HoldOut;

/// <summary>
/// The component that makes a worker a courier.
/// </summary>
public sealed class HiddenCourier : HiddenState
{
    /// <summary>
    /// The worker's actor ID.
    /// </summary>
    private readonly int _workerId;

    /// <summary>
    /// The component from before the save.
    /// </summary>
    private readonly CourierComponent _component;

    /// <summary>
    /// Creates the record.
    /// </summary>
    /// <param name="workerId">The worker's actor ID.</param>
    /// <param name="component">The worker's courier component.</param>
    private HiddenCourier(
        int workerId,
        CourierComponent component
    )
    {
        _workerId = workerId;
        _component = component;
    }

    /// <summary>
    /// Finds a worker's courier component, or returns null when they are not a courier.
    /// </summary>
    /// <param name="workerId">The worker's actor ID.</param>
    public static HiddenCourier TryFind(int workerId)
    {
        return CourierComponent.Components.Has(workerId)
            ? new HiddenCourier(
                workerId,
                CourierComponent.Components.Get(workerId)
            )
            : null;
    }

    /// <summary>
    /// Removes the component without notifying the game.
    /// </summary>
    public override void Hide()
    {
        CourierComponent.Components.Remove(
            _workerId,
            false
        );
    }

    /// <summary>
    /// Adds the component again, unless it is still there.
    /// </summary>
    public override void Restore()
    {
        if (!CourierComponent.Components.Has(_workerId))
        {
            CourierComponent.Components.Add(
                _workerId,
                _component,
                false,
                false
            );
        }
    }
}
