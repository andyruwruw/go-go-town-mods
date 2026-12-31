using System;
using System.Collections.Generic;
using System.Linq;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The settings of a piece. The game stores them with the piece, so this is only a copy to work with.
/// </summary>
public sealed class PieceSetup
{
    /// <summary>
    /// The setup of a piece that nothing is set on.
    /// </summary>
    public static readonly PieceSetup Plain = new();

    /// <summary>
    /// The number of the look, which stands for an exit or a color in <see cref="PieceLooks"/>.
    /// </summary>
    /// <value>The first look by default.</value>
    public int Look { get; init; }

    /// <summary>
    /// How many items a stacker collects, or a splitter hands on at a time.
    /// </summary>
    /// <value>1 by default, as for all other pieces.</value>
    public int Amount { get; init; } = 1;

    /// <summary>
    /// Asset names of the items set for the sides of a sorter, or for the front of a smart grabber. Sides that take any
    /// item are missing.
    /// </summary>
    /// <value>Empty by default.</value>
    public IReadOnlyDictionary<Side, string> Items { get; init; } = new Dictionary<Side, string>();

    /// <summary>
    /// Returns the item set for a side, or null for any item.
    /// </summary>
    /// <param name="side">The side of a sorter. A smart grabber only uses the front.</param>
    public string ItemFor(Side side)
    {
        return Items.TryGetValue(
            side,
            out string item
        ) ? item : null;
    }

    /// <summary>
    /// Returns true when nothing differs from another setup.
    /// </summary>
    /// <param name="other">The other setup.</param>
    public bool IsSameAs(PieceSetup other)
    {
        return Look == other.Look
            && Amount == other.Amount
            && Items.Count == other.Items.Count
            && Items.All(item => string.Equals(
                other.ItemFor(item.Key),
                item.Value,
                StringComparison.Ordinal
            ));
    }
}
