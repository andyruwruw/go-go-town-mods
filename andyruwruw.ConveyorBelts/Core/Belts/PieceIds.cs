using System;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The IDs that saves know the pieces by. Changing one loses the placed pieces of that kind.
/// </summary>
public static class PieceIds
{
    /// <summary>
    /// Returns the ID of a piece.
    /// </summary>
    /// <param name="kind">The piece.</param>
    public static string Of(BeltKind kind)
    {
        return kind switch
        {
            BeltKind.Conveyor => "conveyor",
            BeltKind.Grabber => "grabber",
            BeltKind.RotatingGrabber => "rotating-grabber",
            BeltKind.SmartGrabber => "smart-grabber",
            BeltKind.Sorter => "sorter",
            BeltKind.RoundRobin => "round-robin",
            BeltKind.Stacker => "stacker",
            BeltKind.Splitter => "splitter",
            BeltKind.Teleporter => "teleporter",
            _ => throw new ArgumentOutOfRangeException(
                nameof(kind),
                kind,
                null
            ),
        };
    }
}
