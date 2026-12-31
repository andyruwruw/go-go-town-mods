using System;
using System.Collections.Generic;
using Core.Actors.Types;
using Core.Couriers;
using GoGoTownMods.MoreServiceEmployees.Core;
using GoGoTownMods.Shared;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace GoGoTownMods.MoreServiceEmployees;

/// <summary>
/// Reads the orders of couriers before a save, and gives them back after loading. Their items are still in their
/// backpacks then.
/// </summary>
public sealed class CourierOrders
{
    /// <summary>
    /// The game's item types by asset name, only kept while orders are given back.
    /// </summary>
    private Dictionary<string, ItemActorType> _itemTypes;

    /// <summary>
    /// Returns a courier's current order, or null when they have none.
    /// </summary>
    /// <param name="courierId">The courier's actor ID.</param>
    public static CourierWork Capture(int courierId)
    {
        CourierComponent courier = CourierComponent.Components.Get(courierId);
        int clientId = courier.ActiveOrderClient;
        if (courier.State == CourierComponent.EState.Idle || clientId <= 0 || !CourierClientModule.Components.Has(clientId))
        {
            return null;
        }

        CourierClientModule.Component client = CourierClientModule.Components.Get(clientId);
        if (client == null || !client.HasOrderForCourier(courierId))
        {
            return null;
        }

        CourierOrder order = client.GetOrderForCourier(courierId);
        var work = new CourierWork
        {
            State = (int)courier.State,
            ClientId = clientId,
            Priority = order.Priority,
        };
        if (order.ItemsToCollect != null)
        {
            foreach (Il2CppSystem.Collections.Generic.KeyValuePair<ItemActorType, int> item in order.ItemsToCollect)
            {
                if (item.Key != null && item.Value > 0)
                {
                    work.Items.Add(new OrderItem(
                        item.Key.name,
                        item.Value
                    ));
                }
            }
        }

        return work.Items.Count > 0 ? work : null;
    }

    /// <summary>
    /// Returns the loaded item types by asset name.
    /// </summary>
    private static Dictionary<string, ItemActorType> FindItemTypes()
    {
        var types = new Dictionary<string, ItemActorType>();
        foreach (UnityEngine.Object obj in Resources.FindObjectsOfTypeAll(Il2CppType.Of<ItemActorType>()))
        {
            ItemActorType type = obj?.TryCast<ItemActorType>();
            if (type != null)
            {
                types.TryAdd(
                    type.name,
                    type
                );
            }
        }

        return types;
    }

    /// <summary>
    /// Gives couriers their stored orders back, and returns how many resumed.
    /// </summary>
    /// <param name="assignments">The workers that are back in their extra slots.</param>
    public int Resume(IEnumerable<SlotAssignment> assignments)
    {
        int resumed = 0;
        foreach (SlotAssignment assignment in assignments)
        {
            try
            {
                if (assignment.Courier != null && TryResume(
                    assignment.WorkerId,
                    assignment.Courier
                ))
                {
                    resumed++;
                }
            }
            catch (Exception ex)
            {
                ModPlugin.Logger.LogError($"Courier {assignment.WorkerId} could not resume its order: {ex}");
            }
        }

        _itemTypes = null;
        return resumed;
    }

    /// <summary>
    /// Gives a courier their order back, or returns false when that is no longer possible.
    /// </summary>
    /// <param name="courierId">The courier's actor ID.</param>
    /// <param name="work">The stored order.</param>
    private bool TryResume(
        int courierId,
        CourierWork work
    )
    {
        if (work.State == (int)CourierComponent.EState.Idle
            || !CourierComponent.Components.Has(courierId)
            || !CourierClientModule.Components.Has(work.ClientId))
        {
            return false;
        }

        CourierClientModule.Component client = CourierClientModule.Components.Get(work.ClientId);
        if (client == null || client.HasOrderForCourier(courierId))
        {
            return false;
        }

        _itemTypes ??= FindItemTypes();
        var items = new Il2CppSystem.Collections.Generic.Dictionary<ItemActorType, int>();
        foreach (OrderItem item in work.Items)
        {
            if (item?.TypeName != null && item.Count > 0 && _itemTypes.TryGetValue(
                item.TypeName,
                out ItemActorType type
            ))
            {
                items[type] = item.Count;
            }
        }

        if (items.Count == 0)
        {
            return false;
        }

        var order = new CourierOrder
        {
            ClientId = work.ClientId,
            CourierId = courierId,
            ItemsToCollect = items,
            Priority = work.Priority,
        };
        CourierClientModule.Component.AcceptOrder(
            work.ClientId,
            courierId,
            order,
            client.LastOrderTime
        );

        CourierComponent courier = CourierComponent.Components.Get(courierId);
        courier.ActiveOrderClient = work.ClientId;
        courier.State = (CourierComponent.EState)work.State;
        CourierComponent.Components.Commit(
            courier,
            true
        );
        return true;
    }
}
