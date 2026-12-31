using Core.Networking;
using GoGoTownMods.SaveData.Core.Sharing;
using GoGoTownMods.SaveData.Core.Towns;

namespace GoGoTownMods.SaveData.Sharing;

/// <summary>
/// Keeps track of one guest's machine for the host: its connection, what it was told, and what still has to be sent.
/// </summary>
internal sealed class ConnectedGuest
{
    /// <summary>
    /// Starts keeping track of a machine.
    /// </summary>
    /// <param name="connection">The game's connection to the machine.</param>
    /// <param name="town">Sends the town to this machine if its player asks for it.</param>
    public ConnectedGuest(
        ServerManager.ConnectionInfo connection,
        TownFeed town
    )
    {
        Connection = connection;
        Town = town;
        Mods = new CoopGuest(HasPlayer);
    }

    /// <summary>
    /// The game's connection to this machine, which messages are sent through.
    /// </summary>
    public ServerManager.ConnectionInfo Connection { get; }

    /// <summary>
    /// Puts this machine's messages together.
    /// </summary>
    public ShareText Incoming { get; } = new();

    /// <summary>
    /// True once this machine has said hello, so it has the mod.
    /// </summary>
    public bool HasMod { get; set; }

    /// <summary>
    /// Sends the town to this machine if its player asks for it.
    /// </summary>
    public TownFeed Town { get; }

    /// <summary>
    /// This machine as other mods know it.
    /// </summary>
    public CoopGuest Mods { get; }

    /// <summary>
    /// True once a chat line has told this machine about objects from mods.
    /// </summary>
    public bool KnowsOfObjects { get; set; }

    /// <summary>
    /// True once a chat line told this machine about objects from mods or importing the town.
    /// </summary>
    public bool KnowsOfTown { get; set; }

    /// <summary>
    /// The player's own machine only counts as joined once its player has finished loading.
    /// </summary>
    public bool HasLoaded => Connection.HasPlayers && ServerManager.Instance.HasRemotePlayerFullyLoaded(Connection.PlayerIds[0]);

    /// <summary>
    /// True for a player at this machine.
    /// </summary>
    /// <param name="playerId">The player's ID.</param>
    private bool HasPlayer(int playerId)
    {
        return Connection.PlayerIds?.Contains(playerId) == true;
    }
}
