using System;
using System.Collections.Generic;
using System.Linq;
using Core.Couriers;
using GoGoTownMods.MoreServiceEmployees.Core;
using Il2CppOrders = Il2CppSystem.Collections.Generic.List<Core.Couriers.CourierOrder>;
using Il2CppOrderSequence = Il2CppSystem.Collections.Generic.IEnumerable<Core.Couriers.CourierOrder>;

namespace GoGoTownMods.MoreServiceEmployees.HoldOut;

/// <summary>
/// The orders of extra couriers in the list of one client.
///
/// Never pass a <c>CourierOrder</c> by value here. It is a non-blittable struct, which interop can't handle.
/// </summary>
public sealed class HiddenClientOrders : HiddenState
{
    /// <summary>
    /// The client.
    /// </summary>
    private readonly CourierClientModule.Component _client;

    /// <summary>
    /// The actor IDs of the couriers with an order from this client.
    /// </summary>
    private readonly IReadOnlyCollection<int> _courierIds;

    /// <summary>
    /// The client's own list of orders.
    /// </summary>
    private readonly Il2CppOrders _live;

    /// <summary>
    /// A copy of the list from before the save.
    /// </summary>
    private readonly Il2CppOrders _backup;

    /// <summary>
    /// Creates the record.
    /// </summary>
    /// <param name="client">The client.</param>
    /// <param name="courierIds">The actor IDs of the couriers with an order from this client.</param>
    /// <param name="live">The client's own list of orders.</param>
    /// <param name="backup">A copy of the list.</param>
    private HiddenClientOrders(
        CourierClientModule.Component client,
        IReadOnlyCollection<int> courierIds,
        Il2CppOrders live,
        Il2CppOrders backup
    )
    {
        _client = client;
        _courierIds = courierIds;
        _live = live;
        _backup = backup;
    }

    /// <summary>
    /// Finds the orders that couriers have from a client, or returns null when there are none.
    /// </summary>
    /// <param name="clientId">The client's actor ID.</param>
    /// <param name="courierIds">The actor IDs of the extra couriers.</param>
    public static HiddenClientOrders TryFind(
        int clientId,
        IReadOnlyCollection<int> courierIds
    )
    {
        if (!CourierClientModule.Components.Has(clientId))
        {
            return null;
        }

        CourierClientModule.Component client = CourierClientModule.Components.Get(clientId);
        Il2CppOrders live = client?.ActiveOrders;
        if (live == null || live.Count == 0)
        {
            return null;
        }

        List<int> withOrders = courierIds.Where(courierId => client.HasOrderForCourier(courierId)).ToList();
        if (withOrders.Count == 0)
        {
            return null;
        }

        var backup = new Il2CppOrders();
        backup.AddRange(live.Cast<Il2CppOrderSequence>());
        return new HiddenClientOrders(
            client,
            withOrders,
            live,
            backup
        );
    }

    /// <summary>
    /// Removes the couriers' orders from the list.
    /// </summary>
    public override void Hide()
    {
        foreach (int courierId in _courierIds)
        {
            while (_client.HasOrderForCourier(courierId))
            {
                if (!_client.RemoveOrder(courierId))
                {
                    throw new InvalidOperationException($"Courier {courierId}'s order could not be removed.");
                }
            }
        }
    }

    /// <summary>
    /// Fills the list again from the copy.
    /// </summary>
    public override void Restore()
    {
        _live.Clear();
        _live.AddRange(_backup.Cast<Il2CppOrderSequence>());
    }
}
