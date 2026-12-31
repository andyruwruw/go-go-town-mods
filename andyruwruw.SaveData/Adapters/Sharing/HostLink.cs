using System;
using System.Collections.Generic;
using System.Linq;
using Core.Commands;
using Core.Networking;
using Core.Networking.Chat;
using Core.Player;
using GoGoTownMods.SaveData.Core.Sharing;
using GoGoTownMods.SaveData.Core.Towns;
using GoGoTownMods.SaveData.Props;
using GoGoTownMods.SaveData.Towns;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace GoGoTownMods.SaveData.Sharing;

/// <summary>
/// The host's side of online co-op: greets players who join, agrees with guests on the props of mods both have, passes
/// on messages of mods, and sends the town to those who may import it.
/// </summary>
internal sealed class HostLink : ShareLink
{
    /// <summary>
    /// The time between two checks for new guests, in milliseconds.
    /// </summary>
    private const long MillisecondsBetweenChecks = 500;

    /// <summary>
    /// The props mods added, and their objects in this town.
    /// </summary>
    private readonly PropService _props;

    /// <summary>
    /// Reads this town for guests who import it.
    /// </summary>
    private readonly GameTowns _towns;

    /// <summary>
    /// The channels of other mods.
    /// </summary>
    private readonly ChannelHub _channels;

    /// <summary>
    /// The player's settings.
    /// </summary>
    private readonly SaveDataSettings _settings;

    /// <summary>
    /// The connected machines, by the address of the game's connection to each.
    /// </summary>
    private readonly Dictionary<IntPtr, ConnectedGuest> _guests = new();

    /// <summary>
    /// Message pieces that have arrived since the last frame, with their sender. Also the lock, because the game may
    /// deliver them on another thread.
    /// </summary>
    private readonly Queue<KeyValuePair<IConnection, string>> _received = new();

    /// <summary>
    /// The handler the game calls for each message from a guest. Kept in a field so it is not garbage collected.
    /// </summary>
    private Il2CppSystem.Action<IConnection, CMD_SetCustomName> _listener;

    /// <summary>
    /// The time of the next check for new guests.
    /// </summary>
    private long _nextCheck;

    /// <summary>
    /// True once the log says that chat is not available.
    /// </summary>
    private bool _saidNoChat;

    /// <summary>
    /// Creates the host's end.
    /// </summary>
    /// <param name="props">The props mods added, and their objects in this town.</param>
    /// <param name="towns">Reads this town for guests who import it.</param>
    /// <param name="channels">The channels of other mods.</param>
    /// <param name="settings">The player's settings, read every frame.</param>
    /// <param name="log">The log to write problems to.</param>
    public HostLink(
        PropService props,
        GameTowns towns,
        ChannelHub channels,
        SaveDataSettings settings,
        ISaveDataLog log
    ) : base(log)
    {
        _props = props;
        _towns = towns;
        _channels = channels;
        _settings = settings;
    }

    /// <summary>
    /// Sends a guest a message.
    /// </summary>
    /// <param name="guest">The guest who gets it.</param>
    /// <param name="message">The message.</param>
    private static void Send(
        ConnectedGuest guest,
        HostMessage message
    )
    {
        foreach (Il2CppStructArray<byte> piece in Pack(
            PlayerManager.LocalPrimaryId,
            message
        ))
        {
            ServerManager.Instance.AddMessage(
                guest.Connection,
                Channel,
                piece
            );
        }
    }

    /// <summary>
    /// True when guests may see the objects or import the town.
    /// </summary>
    protected override bool IsWanted => _settings.ShareObjects || _settings.LetGuestsImportTown;

    /// <summary>
    /// True while this machine hosts an online game.
    /// </summary>
    protected override bool IsInSession => NetworkState.IsOnlineCoopHost;

    /// <summary>
    /// True when the host has something to offer: objects from mods or town imports.
    /// </summary>
    protected override bool ShouldOpen => ServerManager.Instance != null && (_settings.LetGuestsImportTown || _props.Modded.Numbers.Count > 0);

    /// <summary>
    /// Starts listening to guests.
    /// </summary>
    protected override void Listen()
    {
        _listener = (Action<IConnection, CMD_SetCustomName>)OnReceived;
        NetworkMessage.ListenOnServer(
            Channel,
            _listener
        );
    }

    /// <summary>
    /// Stops listening to guests.
    /// </summary>
    protected override void StopListening()
    {
        NetworkMessage.StopListeningOnServer(
            Channel,
            _listener
        );
    }

    /// <summary>
    /// Forgets all guests and drops everything that has arrived.
    /// </summary>
    protected override void Forget()
    {
        foreach (IntPtr guest in _guests.Keys.ToList())
        {
            Remove(guest);
        }

        _nextCheck = 0;
        _saidNoChat = false;
        lock (_received)
        {
            _received.Clear();
        }
    }

    /// <summary>
    /// Answers guests every frame, and looks for new guests twice a second.
    /// </summary>
    /// <param name="now">A running clock in milliseconds.</param>
    protected override void Run(long now)
    {
        ReadReplies();
        SendTowns(now);
        SendModMessages();
        if (now >= _nextCheck)
        {
            _nextCheck = now + MillisecondsBetweenChecks;
            MeetGuests();
        }
    }

    /// <summary>
    /// Keeps a piece from a guest for the next frame.
    /// </summary>
    /// <param name="connection">The machine it came from.</param>
    /// <param name="message">The rename command whose name is the piece.</param>
    private void OnReceived(
        IConnection connection,
        CMD_SetCustomName message
    )
    {
        if (!IsRunning)
        {
            return;
        }

        lock (_received)
        {
            _received.Enqueue(new KeyValuePair<IConnection, string>(
                connection,
                message?.m_name
            ));
        }
    }

    /// <summary>
    /// Takes the oldest piece that has arrived.
    /// </summary>
    /// <param name="connection">The machine it came from.</param>
    /// <param name="piece">The piece, if there was one.</param>
    private bool TryReceive(
        out IConnection connection,
        out string piece
    )
    {
        lock (_received)
        {
            bool any = _received.TryDequeue(out KeyValuePair<IConnection, string> next);
            connection = next.Key;
            piece = next.Value;
            return any;
        }
    }

    /// <summary>
    /// Takes in what guests have sent since the last frame.
    /// </summary>
    private void ReadReplies()
    {
        while (TryReceive(
            out IConnection connection,
            out string piece
        ))
        {
            ConnectedGuest guest = GuestOf(ServerManager.Instance.GetConnectionInfo(connection));
            ShareReply reply = guest?.Incoming.Read<ShareReply>(piece);
            if (reply != null)
            {
                Take(
                    guest,
                    reply
                );
            }
        }
    }

    /// <summary>
    /// Answers a guest's message.
    /// </summary>
    /// <param name="guest">The guest who sent it.</param>
    /// <param name="reply">The message.</param>
    private void Take(
        ConnectedGuest guest,
        ShareReply reply
    )
    {
        if (reply.Town != null)
        {
            Answer(
                guest,
                reply.Town
            );
        }
        else if (reply.Mod != null)
        {
            _channels.Take(
                guest.Mods,
                reply.Mod
            );
        }
        else if (reply.Types != null)
        {
            Log.Detail($"A guest has {reply.Types.Count} of {_props.Modded.Numbers.Count} props from mods.");
            _props.Guests.Release(
                guest.Connection,
                reply.Types
            );
            _channels.Join(
                guest.Mods,
                reply.Channels
            );
        }
        else if (reply.Protocol != ShareGreeting.Protocol)
        {
            Log.Info($"A guest has another version of SaveData (protocol {reply.Protocol}, this one {ShareGreeting.Protocol}), so they don't see objects from mods.");
        }
        else
        {
            guest.HasMod = true;
            Send(
                guest,
                new HostMessage
                {
                    Types = _settings.ShareObjects ? _props.Modded.Numbers : new Dictionary<string, int>(),
                    Channels = _settings.ShareObjects ? _channels.Mods : new List<string>(),
                }
            );
        }
    }

    /// <summary>
    /// Takes in a message about importing the town. A new import waits while the game writes a save.
    /// </summary>
    /// <param name="guest">The machine it came from.</param>
    /// <param name="ask">The message.</param>
    private void Answer(
        ConnectedGuest guest,
        TownAsk ask
    )
    {
        if (ask.Import == guest.Town.Import || !_towns.IsSaving)
        {
            guest.Town.Take(
                ask,
                MayImport(guest)
            );
        }
    }

    /// <summary>
    /// True for a guest the host trusts to manage the town, such as a Vice-Mayor.
    /// </summary>
    /// <param name="guest">The machine; one player on it with that permission is enough.</param>
    private bool MayImport(ConnectedGuest guest)
    {
        if (!_settings.LetGuestsImportTown)
        {
            return false;
        }

        Il2CppSystem.Collections.Generic.List<int> players = guest.Connection.PlayerIds;
        for (int i = 0; i < players.Count; i++)
        {
            if (PlayerPermissionSO.HasPermission(
                players[i],
                PlayerPermissionSO.EMPPermission.Manage
            ))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Greets machines whose player has just joined, and forgets those that left.
    /// </summary>
    private void MeetGuests()
    {
        var connected = new HashSet<IntPtr>();
        Il2CppSystem.Collections.Generic.List<ServerManager.ConnectionInfo> connections = ServerManager.Instance.Connections;
        for (int i = 0; connections != null && i < connections.Count; i++)
        {
            ConnectedGuest guest = GuestOf(connections[i]);
            if (guest == null)
            {
                continue;
            }

            connected.Add(guest.Connection.Pointer);
            if (!guest.HasMod && guest.HasLoaded)
            {
                Greet(guest);
            }
        }

        foreach (IntPtr gone in _guests.Keys.Where(key => !connected.Contains(key)).ToList())
        {
            Remove(gone);
        }
    }

    /// <summary>
    /// Forgets a machine, and tells the mods that it is gone.
    /// </summary>
    /// <param name="key">The address of the game's connection to it.</param>
    private void Remove(IntPtr key)
    {
        if (_guests.Remove(
            key,
            out ConnectedGuest guest
        ))
        {
            _channels.Leave(guest.Mods);
        }
    }

    /// <summary>
    /// Finds or starts the record of a machine, or returns null when the game doesn't know it any more.
    /// </summary>
    /// <param name="connection">The game's connection to the machine.</param>
    private ConnectedGuest GuestOf(ServerManager.ConnectionInfo connection)
    {
        if (connection == null)
        {
            return null;
        }

        if (!_guests.TryGetValue(
            connection.Pointer,
            out ConnectedGuest guest
        ))
        {
            guest = new ConnectedGuest(
                connection,
                new TownFeed(
                    _towns.ReadRunning,
                    Log
                )
            );
            _guests[connection.Pointer] = guest;
        }

        return guest;
    }

    /// <summary>
    /// Tells a guest once about each thing the mod could do for them.
    /// </summary>
    /// <param name="guest">A machine that has not said hello yet.</param>
    private void Greet(ConnectedGuest guest)
    {
        if (!guest.KnowsOfObjects && _settings.ShareObjects && _props.Modded.Numbers.Count > 0)
        {
            // Also while nothing is built yet, because only then a guest with the mods can build the first one.
            guest.KnowsOfObjects = guest.KnowsOfTown = SayInChat(
                guest,
                GreetingTopic.Objects
            );
        }
        else if (!guest.KnowsOfTown && MayImport(guest))
        {
            guest.KnowsOfTown = SayInChat(
                guest,
                GreetingTopic.Town
            );
        }
    }

    /// <summary>
    /// Sends a chat line only to the machine that joined, or returns false when the game doesn't allow chat.
    /// </summary>
    /// <param name="guest">The guest who gets the line.</param>
    /// <param name="topic">The reason for the greeting.</param>
    private bool SayInChat(
        ConnectedGuest guest,
        GreetingTopic topic
    )
    {
        if (!ChatHistory.CanChat())
        {
            if (!_saidNoChat)
            {
                _saidNoChat = true;
                Log.Info("Chat is not available, so guests can't be told about this mod: they don't see objects from mods and can't import the town.");
            }

            return false;
        }

        var line = new ChatHistory.ChatMessage
        {
            SourceActorId = PlayerManager.LocalPrimaryId,
            Data = ShareGreeting.Write(
                topic,
                ChatHistory.MESSAGE_LENGTH
            ),
        };
        ServerManager.Instance.AddMessage(
            guest.Connection,
            NetworkMessage.MessageType.CHAT,
            line.Serialize()
        );
        return true;
    }

    /// <summary>
    /// Sends the next block to each guest who imports the town.
    /// </summary>
    /// <param name="now">A running clock in milliseconds.</param>
    private void SendTowns(long now)
    {
        foreach (ConnectedGuest guest in _guests.Values)
        {
            TownPart part = guest.Town.Next(now);
            if (part != null)
            {
                Send(
                    guest,
                    new HostMessage { Town = part }
                );
            }
        }
    }

    /// <summary>
    /// Sends what mods have for the guests.
    /// </summary>
    private void SendModMessages()
    {
        foreach (ConnectedGuest guest in _guests.Values)
        {
            while (guest.Mods.Outgoing.TryDequeue(out ModMessage message))
            {
                Send(
                    guest,
                    new HostMessage { Mod = message }
                );
            }
        }
    }
}
