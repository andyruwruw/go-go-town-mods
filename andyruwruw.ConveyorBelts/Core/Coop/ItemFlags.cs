using System;

namespace GoGoTownMods.ConveyorBelts.Core.Coop;

/// <summary>
/// The parts that an <see cref="ItemState"/> has, above the two bits of its <see cref="ItemState.Heading"/>. They are
/// bits in messages, so never change one without raising the version in <see cref="CoopMessage"/>.
/// </summary>
[Flags]
internal enum ItemFlags : byte
{
    /// <summary>
    /// The bits of the heading.
    /// </summary>
    Heading = 3,

    /// <summary>
    /// It has <see cref="ItemState.Teleported"/>.
    /// </summary>
    Teleported = 4,

    /// <summary>
    /// It is on its way to a building, and has an <see cref="ItemState.Wall"/>.
    /// </summary>
    Undelivered = 8,

    /// <summary>
    /// A building has it.
    /// </summary>
    Delivered = 16,

    /// <summary>
    /// A building shows it.
    /// </summary>
    InBuilding = 32,

    /// <summary>
    /// It has an <see cref="ItemState.Origin"/>.
    /// </summary>
    Origin = 64,

    /// <summary>
    /// It has a <see cref="ItemState.Below"/>.
    /// </summary>
    Below = 128,
}
