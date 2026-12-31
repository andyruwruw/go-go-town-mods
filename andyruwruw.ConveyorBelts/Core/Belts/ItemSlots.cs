using System;
using System.Collections.Generic;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The slots for items that smart grabbers and sorters show in the game's Manage menu.
/// </summary>
public static class ItemSlots
{
    /// <summary>
    /// The slot of a smart grabber.
    /// </summary>
    private static readonly Side[] SmartGrabber = { Side.Front };

    /// <summary>
    /// The slots of a sorter, in the order of the menu.
    /// </summary>
    private static readonly Side[] Sorter = { Side.Left, Side.Front, Side.Right };

    /// <summary>
    /// Returns the number the game knows the slot of a side by. Towns store it, so never change one.
    /// </summary>
    /// <param name="side">The side.</param>
    public static int IdOf(Side side)
    {
        return (int)side + 1;
    }

    /// <summary>
    /// Returns the side of a slot.
    /// </summary>
    /// <param name="id">The number the game knows the slot by.</param>
    public static Side SideOf(int id)
    {
        return (Side)(id - 1);
    }

    /// <summary>
    /// Returns the sides an item can be set for, none for most pieces.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    public static IReadOnlyList<Side> Of(BeltKind kind)
    {
        return kind switch
        {
            BeltKind.SmartGrabber => SmartGrabber,
            BeltKind.Sorter => Sorter,
            _ => Array.Empty<Side>(),
        };
    }
}
