namespace GoGoTownMods.MoreServiceEmployees.Core;

/// <summary>
/// An item type in a courier's order.
/// </summary>
public sealed class OrderItem
{
    /// <summary>
    /// Creates an empty one for the serializer.
    /// </summary>
    public OrderItem()
    {
    }

    /// <summary>
    /// Creates an item type of an order.
    /// </summary>
    /// <param name="typeName">The asset name of the item type.</param>
    /// <param name="count">How many to collect.</param>
    public OrderItem(
        string typeName,
        int count
    )
    {
        TypeName = typeName;
        Count = count;
    }

    /// <summary>
    /// The asset name of the item type.
    /// </summary>
    public string TypeName { get; set; }

    /// <summary>
    /// How many to collect.
    /// </summary>
    public int Count { get; set; }
}
