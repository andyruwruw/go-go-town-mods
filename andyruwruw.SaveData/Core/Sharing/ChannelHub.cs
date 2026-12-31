using System;
using System.Collections.Generic;
using System.Linq;

namespace GoGoTownMods.SaveData.Core.Sharing;

/// <summary>
/// The channels of all mods. It connects the ones that both sides have, and gives each message to its mod.
/// </summary>
internal sealed class ChannelHub
{
    /// <summary>
    /// The channels by the plugin GUID of their mod.
    /// </summary>
    private readonly Dictionary<string, CoopChannel> _channels = new(StringComparer.Ordinal);

    /// <summary>
    /// The log for handlers of mods that fail.
    /// </summary>
    private readonly ISaveDataLog _log;

    /// <summary>
    /// Creates a hub without channels.
    /// </summary>
    /// <param name="log">The log for handlers of mods that fail.</param>
    public ChannelHub(ISaveDataLog log)
    {
        _log = log;
    }

    /// <summary>
    /// The plugin GUIDs of the mods that have a channel.
    /// </summary>
    public List<string> Mods => _channels.Keys.ToList();

    /// <summary>
    /// Returns the channel of a mod, and makes it the first time.
    /// </summary>
    /// <param name="modId">The mod's plugin GUID.</param>
    public CoopChannel Open(string modId)
    {
        if (string.IsNullOrWhiteSpace(modId))
        {
            throw new ArgumentException(
                "A channel needs your plugin's GUID.",
                nameof(modId)
            );
        }

        if (!_channels.TryGetValue(
            modId,
            out CoopChannel channel
        ))
        {
            channel = new CoopChannel(
                modId,
                _log
            );
            _channels[modId] = channel;
        }

        return channel;
    }

    /// <summary>
    /// Connects a guest to the channels they have too, on the host.
    /// </summary>
    /// <param name="guest">The guest's computer.</param>
    /// <param name="mods">The mods that have a channel there, or null from an older version.</param>
    public void Join(
        CoopGuest guest,
        IEnumerable<string> mods
    )
    {
        Leave(guest);
        foreach (CoopChannel channel in Both(mods))
        {
            channel.Add(guest);
        }
    }

    /// <summary>
    /// Takes a guest off all channels.
    /// </summary>
    /// <param name="guest">The guest's computer.</param>
    public void Leave(CoopGuest guest)
    {
        guest.Outgoing.Clear();
        foreach (CoopChannel channel in _channels.Values.ToList())
        {
            channel.Remove(guest);
        }
    }

    /// <summary>
    /// Gives a guest's message to its mod.
    /// </summary>
    /// <param name="guest">The guest's computer.</param>
    /// <param name="message">The message.</param>
    public void Take(
        CoopGuest guest,
        ModMessage message
    )
    {
        Of(message)?.Take(
            guest,
            message.Data
        );
    }

    /// <summary>
    /// Connects the channels the host has too, on a guest.
    /// </summary>
    /// <param name="mods">The mods that have a channel on the host, or null from an older version.</param>
    public void Connect(IEnumerable<string> mods)
    {
        Disconnect();
        foreach (CoopChannel channel in Both(mods))
        {
            channel.Connect();
        }
    }

    /// <summary>
    /// Ends all connections to the host, on a guest.
    /// </summary>
    public void Disconnect()
    {
        foreach (CoopChannel channel in _channels.Values.ToList())
        {
            channel.Disconnect();
        }
    }

    /// <summary>
    /// Ends all connections on either side, when nothing can be sent any more.
    /// </summary>
    public void Close()
    {
        Disconnect();
        foreach (CoopGuest guest in _channels.Values.SelectMany(channel => channel.Guests).Distinct().ToList())
        {
            Leave(guest);
        }
    }

    /// <summary>
    /// Gives a message from the host to its mod.
    /// </summary>
    /// <param name="message">The message.</param>
    public void Take(ModMessage message)
    {
        Of(message)?.Take(message.Data);
    }

    /// <summary>
    /// Takes all messages of mods to the host, the ones of each mod in their order.
    /// </summary>
    public List<ModMessage> TakeOutgoing()
    {
        var messages = new List<ModMessage>();
        foreach (CoopChannel channel in _channels.Values)
        {
            messages.AddRange(channel.Outgoing);
            channel.Outgoing.Clear();
        }

        return messages;
    }

    /// <summary>
    /// Returns the channel a message is for, or null when it is damaged or this computer doesn't have that mod.
    /// </summary>
    /// <param name="message">The message.</param>
    private CoopChannel Of(ModMessage message)
    {
        return message.Mod != null && message.Data != null ? _channels.GetValueOrDefault(message.Mod) : null;
    }

    /// <summary>
    /// Returns the channels that both sides have.
    /// </summary>
    /// <param name="mods">The mods that have a channel on the other side, or null.</param>
    private List<CoopChannel> Both(IEnumerable<string> mods)
    {
        var theirs = new HashSet<string>(mods ?? Enumerable.Empty<string>());
        return _channels.Values.Where(channel => theirs.Contains(channel.ModId)).ToList();
    }
}
