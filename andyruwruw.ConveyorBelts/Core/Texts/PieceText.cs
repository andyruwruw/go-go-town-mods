namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// Texts about the pieces in the game's menus.
/// </summary>
public static class PieceText
{
    /// <summary>
    /// Returns the name of a piece.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    public static string Name(BeltKind kind)
    {
        return kind switch
        {
            BeltKind.RotatingGrabber => "ROTATING GRABBER",
            BeltKind.SmartGrabber => "SMART GRABBER",
            BeltKind.Sorter => "3-WAY SORTER",
            BeltKind.RoundRobin => "ROUND ROBIN",
            _ => kind.ToString().ToUpperInvariant(),
        };
    }

    /// <summary>
    /// Returns the description of a piece.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    public static string Description(BeltKind kind)
    {
        return kind switch
        {
            BeltKind.Conveyor => "Moves items forward, onto the next belt or into the building in front.",
            BeltKind.Grabber => "Takes items from the building or belt behind it and moves them forward.",
            BeltKind.RotatingGrabber => "A grabber that delivers to its left or right, never forward. The variant control swaps the side, before and after placing it.",
            BeltKind.SmartGrabber => "A grabber for one item. Walk up to a placed one and manage it like a shop to choose the item. Without one it takes anything.",
            BeltKind.Sorter => "Sends items left, forward, or right. Walk up to a placed one and manage it like a shop to choose an item for each side. Sides without one take the rest.",
            BeltKind.RoundRobin => "Merges up to three belts into one, always in the same order: one item from each, in turn. When it is a belt's turn, it waits for that belt, even while others are ready. The arrow of the belt whose turn it is lights up.",
            BeltKind.Stacker => "Collects items of one kind in its basket and tips them out as one stack. Walk up to a placed one and manage it like a shop to change the stack size.",
            BeltKind.Splitter => "Its claw takes items off a stack and sets them down on the next piece. Walk up to a placed one and manage it like a shop to change how many it hands on at a time.",
            BeltKind.Teleporter => "Sends items to another teleporter at once, anywhere in town. Every two of the same color are a pair, and both light up. Belts can lead in from every side, and a grabber takes the items off the other end. The variant control changes the color.",
            _ => string.Empty,
        };
    }

    /// <summary>
    /// Returns what can be set on a piece in the game's Manage menu, or nothing for other pieces.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    public static string Setting(BeltKind kind)
    {
        return kind switch
        {
            BeltKind.SmartGrabber => "ITEM TO TAKE",
            BeltKind.Sorter => "ITEM FOR EACH SIDE",
            BeltKind.Stacker => "ITEMS PER STACK",
            BeltKind.Splitter => "ITEMS AT A TIME",
            _ => string.Empty,
        };
    }

    /// <summary>
    /// Returns the text of a slot for an item, such as "LEFT: WOOD".
    /// </summary>
    /// <param name="kind">Smart grabber or sorter.</param>
    /// <param name="side">The side the slot is for.</param>
    /// <param name="item">The name of the item, or null for any item.</param>
    /// <param name="isAnySet">True when an item is set for any side.</param>
    public static string Slot(
        BeltKind kind,
        Side side,
        string item,
        bool isAnySet
    )
    {
        item ??= isAnySet ? "THE REST" : "ANY ITEM";
        return kind == BeltKind.Sorter ? $"{side.ToString().ToUpperInvariant()}: {item}" : item;
    }
}
