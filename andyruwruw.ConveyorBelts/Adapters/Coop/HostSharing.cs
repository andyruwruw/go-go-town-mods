using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using GoGoTownMods.ConveyorBelts.Core.Coop;
using GoGoTownMods.SaveData;
using GoGoTownMods.Shared;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Tells the guests in online co-op what happens on the belts, and which settings count in this town.
///
/// Only guests who have this mod get messages. Everyone else sees the pieces without items.
/// </summary>
internal sealed class HostSharing
{
    /// <summary>
    /// The time between two messages, in seconds.
    /// </summary>
    private const float SendSeconds = 0.1f;

    /// <summary>
    /// Carries the messages.
    /// </summary>
    private readonly CoopChannel _channel;

    /// <summary>
    /// The settings of this player.
    /// </summary>
    private readonly ConveyorSettings _settings;

    /// <summary>
    /// The buildings next to the belts.
    /// </summary>
    private readonly MachineAccess _machines;

    /// <summary>
    /// Writes down what happens.
    /// </summary>
    private readonly BeltRecorder _recorder;

    /// <summary>
    /// The guests who know nothing yet.
    /// </summary>
    private readonly HashSet<CoopGuest> _new = new();

    /// <summary>
    /// The items that players have put on pieces in this frame, with their place before it, in Unity's world.
    /// </summary>
    private readonly Dictionary<BeltItem, Vector3> _fromHands = new();

    /// <summary>
    /// True when guests have to hear about the settings again.
    /// </summary>
    private bool _hasNewSettings;

    /// <summary>
    /// The time of the next message, in seconds of Unity's unscaled time.
    /// </summary>
    private float _sendAt;

    /// <summary>
    /// Creates it, and waits for guests.
    /// </summary>
    /// <param name="channel">Carries the messages.</param>
    /// <param name="settings">The settings of this player.</param>
    /// <param name="network">The pieces with their items.</param>
    /// <param name="machines">The buildings next to the belts.</param>
    public HostSharing(
        CoopChannel channel,
        ConveyorSettings settings,
        BeltNetwork network,
        MachineAccess machines
    )
    {
        _channel = channel;
        _settings = settings;
        _machines = machines;
        _recorder = new BeltRecorder(
            network,
            settings.Speed,
            OriginOf
        );
        channel.GuestJoined += OnGuestJoined;
        channel.GuestLeft += OnGuestLeft;
        settings.Changed += OnSettingsChanged;
    }

    /// <summary>
    /// Takes note of an item that a player has put on a piece.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="place">Its place before, in Unity's world.</param>
    public void NotePlaced(
        BeltItem item,
        Vector3 place
    )
    {
        _fromHands[item] = place;
    }

    /// <summary>
    /// Tells the guests what has happened in this frame.
    /// </summary>
    /// <param name="cells">How many cells a piece at normal speed has moved its item.</param>
    public void Tick(float cells)
    {
        if (_channel.Guests.Count > 0)
        {
            _recorder.Record(cells);
            if (Time.unscaledTime >= _sendAt)
            {
                _sendAt = Time.unscaledTime + SendSeconds;
                Send();
            }
        }

        _fromHands.Clear();
    }

    /// <summary>
    /// Takes note that the guests have to hear about the settings again.
    /// </summary>
    private void OnSettingsChanged()
    {
        _hasNewSettings = true;
    }

    /// <summary>
    /// Sends everything that is new.
    /// </summary>
    private void Send()
    {
        List<byte[]> news = _recorder.Take().Select(CoopMessage.Write).ToList();
        if (_hasNewSettings)
        {
            _hasNewSettings = false;
            _recorder.Repeat();
            news.Insert(
                0,
                CoopMessage.Write(_settings.Share())
            );
        }

        foreach (CoopGuest guest in _channel.Guests.Where(guest => !_new.Contains(guest)))
        {
            Send(
                guest,
                news
            );
        }

        if (_new.Count == 0)
        {
            return;
        }

        List<byte[]> everything = _recorder.TakeAll().Select(CoopMessage.Write).Prepend(CoopMessage.Write(_settings.Share())).ToList();
        foreach (CoopGuest guest in _new)
        {
            Send(
                guest,
                everything
            );
        }

        _new.Clear();
    }

    /// <summary>
    /// Sends messages to one guest.
    /// </summary>
    /// <param name="guest">The guest.</param>
    /// <param name="messages">The messages.</param>
    private void Send(
        CoopGuest guest,
        List<byte[]> messages
    )
    {
        foreach (byte[] message in messages)
        {
            _channel.Send(
                guest,
                message
            );
        }
    }

    /// <summary>
    /// Returns the place that a new item had in a building or a player's hands, from the middle of its cell, or null
    /// when it is not known.
    /// </summary>
    /// <param name="belt">The piece it is on.</param>
    /// <param name="item">The item.</param>
    private System.Numerics.Vector3? OriginOf(
        Belt belt,
        BeltItem item
    )
    {
        Vector3? place = _fromHands.TryGetValue(
            item,
            out Vector3 hands
        ) ? hands : item == belt.Item && !item.HasArrived ? _machines.PlaceTaken(belt.Cell) : null;
        if (place is not Vector3 origin || !TownGrid.TryGetCentre(
            belt.Cell,
            out Vector3 centre
        ))
        {
            return null;
        }

        Vector3 offset = origin - centre;
        return new System.Numerics.Vector3(
            offset.x,
            offset.y,
            offset.z
        );
    }

    /// <summary>
    /// Takes note of a guest who needs to hear everything.
    /// </summary>
    /// <param name="guest">The guest.</param>
    private void OnGuestJoined(CoopGuest guest)
    {
        _new.Add(guest);
        ModPlugin.Logger.LogInfo("A guest with this mod is here and sees the belts run.");
    }

    /// <summary>
    /// Forgets a guest, and what the guests know when it was the last one.
    /// </summary>
    /// <param name="guest">The guest.</param>
    private void OnGuestLeft(CoopGuest guest)
    {
        _new.Remove(guest);
        if (_channel.Guests.Count == 0)
        {
            _recorder.Clear();
        }
    }
}
