using System.Collections.Generic;

namespace GoGoTownMods.MoreServiceEmployees.Core;

/// <summary>
/// The order a courier was on during a save, so they can resume it after loading.
/// </summary>
public sealed class CourierWork
{
    /// <summary>
    /// The actor ID of the client the order is for.
    /// </summary>
    public int ClientId { get; set; }

    /// <summary>
    /// The courier's state, a value of the game's <c>CourierComponent.EState</c>.
    /// </summary>
    public int State { get; set; }

    /// <summary>
    /// The priority of the order.
    /// </summary>
    public int Priority { get; set; }

    /// <summary>
    /// The items to collect.
    /// </summary>
    public List<OrderItem> Items { get; set; } = new();
}
