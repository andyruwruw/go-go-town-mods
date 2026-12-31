using System;
using System.Collections.Generic;
using GoGoTownMods.SaveData.Core.Sharing;

namespace GoGoTownMods.SaveData;

/// <summary>
/// The computer of a guest in online co-op, as the host's <see cref="CoopChannel"/> sees it.
/// </summary>
public sealed class CoopGuest
{
    /// <summary>
    /// Tells whether a player ID belongs to this computer.
    /// </summary>
    private readonly Func<int, bool> _hasPlayer;

    /// <summary>
    /// Creates a guest that no channel knows yet.
    /// </summary>
    /// <param name="hasPlayer">Tells whether a player ID belongs to this computer.</param>
    internal CoopGuest(Func<int, bool> hasPlayer)
    {
        _hasPlayer = hasPlayer;
    }

    /// <summary>
    /// True for a player at this computer. Check it before you act for a player whose ID a guest sent you.
    /// </summary>
    /// <param name="playerId">The player's ID.</param>
    public bool HasPlayer(int playerId)
    {
        return _hasPlayer(playerId);
    }

    /// <summary>
    /// The messages of mods that still have to be sent to this computer, oldest first.
    /// </summary>
    internal Queue<ModMessage> Outgoing { get; } = new();
}
