using System;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// An item of the game and how many of it something takes.
/// </summary>
public readonly struct Ingredient : IEquatable<Ingredient>
{
    /// <summary>
    /// Creates it.
    /// </summary>
    /// <param name="item">The item's asset name.</param>
    /// <param name="amount">How many of the item.</param>
    public Ingredient(
        string item,
        int amount
    )
    {
        Item = item;
        Amount = amount;
    }

    /// <summary>
    /// The item's asset name.
    /// </summary>
    public string Item { get; }

    /// <summary>
    /// How many of the item.
    /// </summary>
    public int Amount { get; }

    /// <summary>
    /// Returns it as a text for logs.
    /// </summary>
    public override string ToString()
    {
        return $"{Amount} {Item}";
    }

    /// <summary>
    /// Whether both are the same number of the same item.
    /// </summary>
    /// <param name="other">The other one.</param>
    public bool Equals(Ingredient other)
    {
        return Item == other.Item && Amount == other.Amount;
    }

    /// <summary>
    /// Whether an object is the same number of the same item.
    /// </summary>
    /// <param name="obj">Any object.</param>
    public override bool Equals(object obj)
    {
        return obj is Ingredient other && Equals(other);
    }

    /// <summary>
    /// Returns a number that is the same for equal ones.
    /// </summary>
    public override int GetHashCode()
    {
        return HashCode.Combine(
            Item,
            Amount
        );
    }
}
