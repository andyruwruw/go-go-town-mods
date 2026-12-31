using System;
using System.Collections.Generic;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The amounts players can choose for stackers and splitters in the game's Manage menu.
/// </summary>
public static class StackSizes
{
    /// <summary>
    /// The stack sizes of stackers.
    /// </summary>
    private static readonly int[] Stacker = { 2, 3, 4, 5, 6, 8, 10, 15, 20 };

    /// <summary>
    /// How many items splitters hand on at a time.
    /// </summary>
    private static readonly int[] Splitter = { 1, 2, 3, 4, 5, 6, 8, 10 };

    /// <summary>
    /// Returns the amounts to choose from, from small to large, or none for other pieces. Towns store how far along
    /// the list the choice is, so changing a list changes the pieces of existing towns.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    public static IReadOnlyList<int> For(BeltKind kind)
    {
        return kind switch
        {
            BeltKind.Stacker => Stacker,
            BeltKind.Splitter => Splitter,
            _ => Array.Empty<int>(),
        };
    }

    /// <summary>
    /// Returns the position of the amount a new piece starts with: 5 for stackers, 1 for splitters.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    public static int DefaultIndex(BeltKind kind)
    {
        return kind == BeltKind.Stacker ? Array.IndexOf(
            Stacker,
            5
        ) : 0;
    }

    /// <summary>
    /// Returns the amount at a position, the nearest one if the position doesn't exist, and 1 for other pieces.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="index">The position, from 0.</param>
    public static int At(
        BeltKind kind,
        int index
    )
    {
        IReadOnlyList<int> amounts = For(kind);
        return amounts.Count == 0 ? 1 : amounts[Math.Clamp(
            index,
            0,
            amounts.Count - 1
        )];
    }
}
