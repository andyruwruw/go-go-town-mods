using System;

namespace GoGoTownMods.ConveyorBelts.Core.Coop;

/// <summary>
/// The parts that a <see cref="PieceChange"/> has. They are bits in messages, so never change one without raising the
/// version in <see cref="CoopMessage"/>.
/// </summary>
[Flags]
internal enum ChangeFlags : byte
{
    /// <summary>
    /// Nothing.
    /// </summary>
    None = 0,

    /// <summary>
    /// The piece is gone.
    /// </summary>
    Gone = 1,

    /// <summary>
    /// It has a <see cref="PieceChange.Place"/>.
    /// </summary>
    Place = 2,

    /// <summary>
    /// It has a <see cref="PieceChange.Load"/>.
    /// </summary>
    Load = 4,

    /// <summary>
    /// The load has a <see cref="PieceLoad.Item"/>.
    /// </summary>
    Item = 8,

    /// <summary>
    /// The load has a <see cref="PieceLoad.Joining"/>.
    /// </summary>
    Joining = 16,

    /// <summary>
    /// The load has a <see cref="PieceLoad.Leaving"/>.
    /// </summary>
    Leaving = 32,

    /// <summary>
    /// The load has an <see cref="PieceLoad.OnTop"/>.
    /// </summary>
    OnTop = 64,

    /// <summary>
    /// The load has a <see cref="PieceLoad.Partner"/>.
    /// </summary>
    Partner = 128,
}
