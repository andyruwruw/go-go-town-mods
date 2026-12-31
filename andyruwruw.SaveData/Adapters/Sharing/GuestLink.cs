using System;
using System.Collections.Generic;
using Core.Commands;
using Core.Networking;
using Core.Player;
using GoGoTownMods.SaveData.Core.Sharing;
using GoGoTownMods.SaveData.Core.Towns;
using GoGoTownMods.SaveData.Props;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace GoGoTownMods.SaveData.Sharing;

/// <summary>
/// The guest's side of online co-op: agrees with the host on the props of mods both have, passes on messages of mods,
/// and imports the host's town when the player asks.
///
/// It stays silent until it sees the host's greeting.
/// </summary>
internal sealed class GuestLink : ShareLink
{
    /// <summary>
    /// Number of times the guest says hello before it gives up.
    /// </summary>
    private const int MaxHellos = 5;

    /// <summary>
    /// The time the host has to answer a hello, in milliseconds.
    /// </summary>
    private const long MillisecondsBetweenHellos = 5000;

    /// <summary>
    /// The props mods added to this player's game.
    /// </summary>
    private readonly ModdedProps _props;

    /// <summary>
    /// The channels of other mods.
    /// </summary>
    private readonly ChannelHub _channels;

    /// <summary>
    /// The player's settings.
    /// </summary>
    private readonly SaveDataSettings _settings;

    /// <summary>
    /// Message pieces that have arrived since the last frame. Also the lock, because the game may deliver them on
    /// another thread.
    /// </summary>
    private readonly Queue<string> _received = new();

    /// <summary>
    /// The handler the game calls for each message from the host. Kept in a field so it is not garbage collected.
    /// </summary>
    private Il2CppSystem.Action<CMD_SetCustomName> _listener;

    /// <summary>
    /// Puts the host's messages together.
    /// </summary>
    private ShareText _incoming = new();

    /// <summary>
    /// True once the host's greeting was seen, until the session ends.
    /// </summary>
    private bool _greeted;

    /// <summary>
    /// True once the host has answered a hello.
    /// </summary>
    private bool _answered;

    /// <summary>
    /// True when the host didn't answer any hello.
    /// </summary>
    private bool _gaveUp;

    /// <summary>
    /// True when the player wanted to see objects from mods at the last hello, to notice when the setting changes.
    /// </summary>
    private bool _takesObjects;

    /// <summary>
    /// Number of hellos sent so far.
    /// </summary>
    private int _hellos;

    /// <summary>
    /// The time to say hello again.
    /// </summary>
    private long _nextHello;

    /// <summary>
    /// Creates the guest's end.
    /// </summary>
    /// <param name="props">The props mods added to this player's game.</param>
    /// <param name="towns">Saves an imported town on this machine.</param>
    /// <param name="channels">The channels of other mods.</param>
    /// <param name="settings">The player's settings, read every frame.</param>
    /// <param name="log">The log to write problems to.</param>
    public GuestLink(
        ModdedProps props,
        ITownStore towns,
        ChannelHub channels,
        SaveDataSettings settings,
        ISaveDataLog log
    ) : base(log)
    {
        _props = props;
        _channels = channels;
        _settings = settings;
        Import = new TownImport(
            towns,
            log
        );
    }

    /// <summary>
    /// Sends the host a message.
    /// </summary>
    /// <param name="reply">The message.</param>
    private static void Send(ShareReply reply)
    {
        int playerId = PlayerManager.LocalPrimaryId;
        foreach (Il2CppStructArray<byte> piece in Pack(
            playerId,
            reply
        ))
        {
            ClientNetworking.Instance.AddMessage(
                Channel,
                piece,
                false,
                playerId
            );
        }
    }

    /// <summary>
    /// The player's import of the host's town, running or not.
    /// </summary>
    public TownImport Import { get; }

    /// <summary>
    /// Starts importing the host's town when the player presses the button.
    /// </summary>
    public void StartImport()
    {
        if (_gaveUp)
        {
            StartOver();
        }

        Import.Start(_greeted && !HasFailed);
    }

    /// <summary>
    /// Answers the host's greeting in the chat, and returns true when the line needn't be shown.
    /// </summary>
    /// <param name="fromPlayerId">The player who wrote the line.</param>
    /// <param name="line">Any chat line.</param>
    public bool TryRecognise(
        int fromPlayerId,
        string line
    )
    {
        if (!ShareGreeting.TryRead(
            line,
            out int protocol
        ) || !IsInSession || PlayerManager.Instance?.IsLocalPlayer(fromPlayerId) == true)
        {
            return false;
        }

        if (protocol != ShareGreeting.Protocol)
        {
            Log.Warning($"The host has another version of SaveData (protocol {protocol}, this one {ShareGreeting.Protocol}), so its objects from mods are not shown and its town can't be imported.");
            return false;
        }

        _greeted = true;
        StartOver();
        return IsWanted;
    }

    /// <summary>
    /// True when the player wants to see the host's objects, or while an import runs.
    /// </summary>
    protected override bool IsWanted => _settings.ShareObjects || Import.IsRunning;

    /// <summary>
    /// True while this machine is a guest in an online game.
    /// </summary>
    protected override bool IsInSession => NetworkState.IsOnlineCoopClient;

    /// <summary>
    /// True once the host is known to have the mod.
    /// </summary>
    protected override bool ShouldOpen => _greeted && ClientNetworking.Instance != null;

    /// <summary>
    /// Forgets the host, and ends a running import.
    /// </summary>
    protected override void OnSessionEnded()
    {
        _greeted = false;
        Import.Stop();
    }

    /// <summary>
    /// Starts listening to the host.
    /// </summary>
    protected override void Listen()
    {
        _listener = (Action<CMD_SetCustomName>)OnReceived;
        NetworkMessage.ListenOnClient(
            Channel,
            _listener
        );
    }

    /// <summary>
    /// Stops listening to the host.
    /// </summary>
    protected override void StopListening()
    {
        NetworkMessage.StopListeningOnClient(
            Channel,
            _listener
        );
    }

    /// <summary>
    /// Ends an import and drops everything that has arrived.
    /// </summary>
    protected override void Forget()
    {
        _takesObjects = false;
        Import.Stop();
        _channels.Disconnect();
        _incoming = new ShareText();
        StartOver();
        lock (_received)
        {
            _received.Clear();
        }
    }

    /// <summary>
    /// Takes in what has arrived and sends the host what there is to say, every frame while the link is open.
    /// </summary>
    /// <param name="now">A running clock in milliseconds.</param>
    protected override void Run(long now)
    {
        FollowObjectSetting();
        while (TryReceive(out string piece))
        {
            HostMessage message = _incoming.Read<HostMessage>(piece);
            if (message?.Types != null)
            {
                Take(message);
            }

            if (message?.Town != null)
            {
                Import.Take(message.Town);
            }

            if (message?.Mod != null)
            {
                _channels.Take(message.Mod);
            }
        }

        SendModMessages();

        if (_answered)
        {
            TownAsk ask = Import.Next(now);
            if (ask != null)
            {
                Send(new ShareReply
                {
                    Protocol = ShareGreeting.Protocol,
                    Town = ask,
                });
            }
        }
        else if (!_gaveUp && now >= _nextHello)
        {
            SayHello(now);
        }
    }

    /// <summary>
    /// Asks the host for the types again when the player turns objects from mods on. Turning them off counts from the
    /// next town they join, because the game can't forget objects it already has.
    /// </summary>
    private void FollowObjectSetting()
    {
        if (_settings.ShareObjects && !_takesObjects)
        {
            StartOver();
        }

        _takesObjects = _settings.ShareObjects;
    }

    /// <summary>
    /// Says hello again, which makes the host send its types again.
    /// </summary>
    private void StartOver()
    {
        _answered = false;
        _gaveUp = false;
        _hellos = 0;
        _nextHello = 0;
    }

    /// <summary>
    /// Uses the host's numbers for the types both have, and tells the host which ones that are, so it sends their
    /// objects. Then it connects the mods both have.
    /// </summary>
    /// <param name="message">The host's answer to a hello.</param>
    private void Take(HostMessage message)
    {
        Dictionary<string, int> numbers = message.Types;
        List<string> both = _props.UseNumbers(_takesObjects ? numbers : new Dictionary<string, int>());
        _answered = true;
        Log.Info($"Connected to the host's SaveData. Both have {both.Count} of the host's {numbers.Count} props from mods.");
        Send(new ShareReply
        {
            Protocol = ShareGreeting.Protocol,
            Types = both,
            Channels = _takesObjects ? _channels.Mods : new List<string>(),
        });
        _channels.Connect(_takesObjects ? message.Channels : null);
    }

    /// <summary>
    /// Sends what mods have for the host.
    /// </summary>
    private void SendModMessages()
    {
        foreach (ModMessage message in _channels.TakeOutgoing())
        {
            Send(new ShareReply
            {
                Protocol = ShareGreeting.Protocol,
                Mod = message,
            });
        }
    }

    /// <summary>
    /// Tells the host that this machine has the mod, or gives up after too many tries.
    /// </summary>
    /// <param name="now">A running clock in milliseconds.</param>
    private void SayHello(long now)
    {
        if (_hellos == MaxHellos)
        {
            _gaveUp = true;
            Import.Stop();
            Log.Warning("The host did not answer, so its objects from mods are not shown.");
            return;
        }

        _hellos++;
        _nextHello = now + MillisecondsBetweenHellos;
        Send(new ShareReply { Protocol = ShareGreeting.Protocol });
    }

    /// <summary>
    /// Keeps a piece from the host for the next frame.
    /// </summary>
    /// <param name="message">The rename command whose name is the piece.</param>
    private void OnReceived(CMD_SetCustomName message)
    {
        if (!IsRunning)
        {
            return;
        }

        lock (_received)
        {
            _received.Enqueue(message?.m_name);
        }
    }

    /// <summary>
    /// Takes the oldest piece that has arrived.
    /// </summary>
    /// <param name="piece">The piece, if there was one.</param>
    private bool TryReceive(out string piece)
    {
        lock (_received)
        {
            return _received.TryDequeue(out piece);
        }
    }
}
