using System;
using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.SaveData.Core;
using GoGoTownMods.SaveData.Core.Sharing;

namespace GoGoTownMods.SaveData;

/// <summary>
/// Carries your mod's own messages between host and guests in online co-op, to and from players who have your mod too.
/// You get it from <c>SaveDataApi.OpenChannel</c>.
///
/// On the host, <see cref="GuestJoined"/> tells you about each guest, who then needs everything your mod knows about
/// the town. On a guest, <see cref="Connected"/> tells you that the host has your mod.
///
/// Messages arrive complete and in the order you sent them. All events are raised on the main thread.
/// </summary>
public sealed class CoopChannel
{
    /// <summary>
    /// The most bytes in one message.
    /// </summary>
    public const int MaxLength = 32 * 1024;

    /// <summary>
    /// Raised on the host when a guest who has your mod is in the town. It comes again, after <see cref="GuestLeft"/>,
    /// if they connect anew.
    /// </summary>
    public event Action<CoopGuest> GuestJoined;

    /// <summary>
    /// Raised on the host when a guest is gone.
    /// </summary>
    public event Action<CoopGuest> GuestLeft;

    /// <summary>
    /// Raised on the host for each message from a guest.
    /// </summary>
    public event Action<CoopGuest, byte[]> ReceivedFromGuest;

    /// <summary>
    /// Raised on a guest once the host is known to have your mod too.
    /// </summary>
    public event Action Connected;

    /// <summary>
    /// Raised on a guest when the online game is over.
    /// </summary>
    public event Action Disconnected;

    /// <summary>
    /// Raised on a guest for each message from the host.
    /// </summary>
    public event Action<byte[]> ReceivedFromHost;

    /// <summary>
    /// The log for handlers that fail.
    /// </summary>
    private readonly ISaveDataLog _log;

    /// <summary>
    /// The guests whose computer has the mod.
    /// </summary>
    private readonly List<CoopGuest> _guests = new();

    /// <summary>
    /// Creates a channel without anybody at the other end.
    /// </summary>
    /// <param name="modId">The plugin GUID of the mod it belongs to.</param>
    /// <param name="log">The log for handlers that fail.</param>
    internal CoopChannel(
        string modId,
        ISaveDataLog log
    )
    {
        ModId = modId;
        _log = log;
    }

    /// <summary>
    /// The plugin GUID it was opened with.
    /// </summary>
    public string ModId { get; }

    /// <summary>
    /// True on a guest while the host is known to have your mod too.
    /// </summary>
    public bool IsConnected { get; private set; }

    /// <summary>
    /// The guests who have your mod, on the host.
    /// </summary>
    public IReadOnlyList<CoopGuest> Guests => _guests;

    /// <summary>
    /// Sends a message to one guest. Nothing happens when they are gone.
    /// </summary>
    /// <param name="guest">One of <see cref="Guests"/>.</param>
    /// <param name="data">The message, at most <see cref="MaxLength"/> bytes.</param>
    public void Send(
        CoopGuest guest,
        byte[] data
    )
    {
        ModMessage message = Pack(data);
        if (_guests.Contains(guest))
        {
            guest.Outgoing.Enqueue(message);
        }
    }

    /// <summary>
    /// Sends a message to all <see cref="Guests"/>.
    /// </summary>
    /// <param name="data">The message, at most <see cref="MaxLength"/> bytes.</param>
    public void SendToGuests(byte[] data)
    {
        ModMessage message = Pack(data);
        foreach (CoopGuest guest in _guests)
        {
            guest.Outgoing.Enqueue(message);
        }
    }

    /// <summary>
    /// Sends a message to the host. Nothing happens unless <see cref="IsConnected"/>.
    /// </summary>
    /// <param name="data">The message, at most <see cref="MaxLength"/> bytes.</param>
    public void SendToHost(byte[] data)
    {
        ModMessage message = Pack(data);
        if (IsConnected)
        {
            Outgoing.Enqueue(message);
        }
    }

    /// <summary>
    /// The messages that still have to be sent to the host, oldest first.
    /// </summary>
    internal Queue<ModMessage> Outgoing { get; } = new();

    /// <summary>
    /// Adds a guest who has the mod.
    /// </summary>
    /// <param name="guest">The guest's computer.</param>
    internal void Add(CoopGuest guest)
    {
        Remove(guest);
        _guests.Add(guest);
        Raise(
            GuestJoined,
            nameof(GuestJoined),
            handler => ((Action<CoopGuest>)handler)(guest)
        );
    }

    /// <summary>
    /// Forgets a guest, if it knows them.
    /// </summary>
    /// <param name="guest">The guest's computer.</param>
    internal void Remove(CoopGuest guest)
    {
        if (_guests.Remove(guest))
        {
            Raise(
                GuestLeft,
                nameof(GuestLeft),
                handler => ((Action<CoopGuest>)handler)(guest)
            );
        }
    }

    /// <summary>
    /// Passes on a message from a guest, unless their computer didn't say that it has the mod.
    /// </summary>
    /// <param name="guest">The guest's computer.</param>
    /// <param name="data">The message.</param>
    internal void Take(
        CoopGuest guest,
        byte[] data
    )
    {
        if (_guests.Contains(guest))
        {
            Raise(
                ReceivedFromGuest,
                nameof(ReceivedFromGuest),
                handler => ((Action<CoopGuest, byte[]>)handler)(
                    guest,
                    data
                )
            );
        }
    }

    /// <summary>
    /// Starts on a guest, when the host has the mod.
    /// </summary>
    internal void Connect()
    {
        Disconnect();
        IsConnected = true;
        Raise(
            Connected,
            nameof(Connected),
            handler => ((Action)handler)()
        );
    }

    /// <summary>
    /// Ends on a guest, if it was connected.
    /// </summary>
    internal void Disconnect()
    {
        Outgoing.Clear();
        if (IsConnected)
        {
            IsConnected = false;
            Raise(
                Disconnected,
                nameof(Disconnected),
                handler => ((Action)handler)()
            );
        }
    }

    /// <summary>
    /// Passes on a message from the host.
    /// </summary>
    /// <param name="data">The message.</param>
    internal void Take(byte[] data)
    {
        if (IsConnected)
        {
            Raise(
                ReceivedFromHost,
                nameof(ReceivedFromHost),
                handler => ((Action<byte[]>)handler)(data)
            );
        }
    }

    /// <summary>
    /// Puts the mod's ID on a message, or throws when it is missing or too long.
    /// </summary>
    /// <param name="data">The message.</param>
    private ModMessage Pack(byte[] data)
    {
        if (data == null)
        {
            throw new ArgumentNullException(nameof(data));
        }

        if (data.Length > MaxLength)
        {
            throw new ArgumentException(
                $"A message can have {MaxLength} bytes, and this one has {data.Length}. Send it in parts.",
                nameof(data)
            );
        }

        return new ModMessage
        {
            Mod = ModId,
            Data = data,
        };
    }

    /// <summary>
    /// Calls the handlers of an event one by one, so that one that fails doesn't stop the others or the connection.
    /// </summary>
    /// <param name="handlers">The event, or null when nobody listens.</param>
    /// <param name="eventName">The name of the event, for the log.</param>
    /// <param name="call">Calls one handler.</param>
    private void Raise(
        Delegate handlers,
        string eventName,
        Action<Delegate> call
    )
    {
        foreach (Delegate handler in handlers?.GetInvocationList() ?? Enumerable.Empty<Delegate>())
        {
            try
            {
                call(handler);
            }
            catch (Exception ex)
            {
                _log.Error($"{ModId}: a {eventName} handler failed: {ExceptionText.Of(ex)}");
            }
        }
    }
}
