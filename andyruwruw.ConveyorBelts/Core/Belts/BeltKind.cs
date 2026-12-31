namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The kinds of pieces, in the order the build menu steps through them. Saves contain the names, so never change one.
/// </summary>
public enum BeltKind
{
    /// <summary>
    /// Moves items forward.
    /// </summary>
    Conveyor,

    /// <summary>
    /// A conveyor that also takes items out of the building or piece behind it.
    /// </summary>
    Grabber,

    /// <summary>
    /// A grabber that delivers to its left or right, never forward.
    /// </summary>
    RotatingGrabber,

    /// <summary>
    /// A grabber for one item, or for any item while none is set.
    /// </summary>
    SmartGrabber,

    /// <summary>
    /// Sends items left, forward, or right, with an item of its own for each side.
    /// </summary>
    Sorter,

    /// <summary>
    /// Merges belts in a fixed order: one item from each in turn, and it waits for the one whose turn it is.
    /// </summary>
    RoundRobin,

    /// <summary>
    /// Collects items into a stack before it moves them on.
    /// </summary>
    Stacker,

    /// <summary>
    /// Hands a stack on in smaller parts.
    /// </summary>
    Splitter,

    /// <summary>
    /// One end of a pair. Items that go in at one end come out at the other.
    /// </summary>
    Teleporter,
}
