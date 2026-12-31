using System.Collections.Generic;
using GoGoTownMods.ConveyorBelts.Core;
using GoGoTownMods.ConveyorBelts.Core.Coop;
using GoGoTownMods.SaveData;
using GoGoTownMods.Shared;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Shows a guest in online co-op what happens on the host's belts, and uses the host's settings while they are there.
/// </summary>
internal sealed class GuestSharing
{
    /// <summary>
    /// Carries the messages.
    /// </summary>
    private readonly CoopChannel _channel;

    /// <summary>
    /// The settings to replace with the host's ones.
    /// </summary>
    private readonly ConveyorSettings _settings;

    /// <summary>
    /// The pieces with their items.
    /// </summary>
    private readonly BeltNetwork _network;

    /// <summary>
    /// Draws the items.
    /// </summary>
    private readonly BeltRenderer _renderer;

    /// <summary>
    /// The buildings next to the belts.
    /// </summary>
    private readonly MachineAccess _machines;

    /// <summary>
    /// Plays what the host has written down.
    /// </summary>
    private readonly BeltPlayback _playback;

    /// <summary>
    /// Whether the log says that a message could not be read. They come all the time, so once is enough.
    /// </summary>
    private bool _hasFailed;

    /// <summary>
    /// Creates it, and waits for a host.
    /// </summary>
    /// <param name="channel">Carries the messages.</param>
    /// <param name="settings">The settings to replace with the host's ones.</param>
    /// <param name="network">The pieces with their items.</param>
    /// <param name="renderer">Draws the items.</param>
    /// <param name="machines">The buildings next to the belts.</param>
    public GuestSharing(
        CoopChannel channel,
        ConveyorSettings settings,
        BeltNetwork network,
        BeltRenderer renderer,
        MachineAccess machines
    )
    {
        _channel = channel;
        _settings = settings;
        _network = network;
        _renderer = renderer;
        _machines = machines;
        var copy = new BeltCopy(
            network,
            settings.Speed
        );
        copy.Appeared += OnAppeared;
        _playback = new BeltPlayback(copy);
        channel.Connected += OnConnected;
        channel.Disconnected += OnDisconnected;
        channel.ReceivedFromHost += OnReceived;
    }

    /// <summary>
    /// True while the host is known to have this mod too.
    /// </summary>
    public bool IsConnected => _channel.IsConnected;

    /// <summary>
    /// Shows what comes next, and returns how many cells an item at normal speed has moved.
    /// </summary>
    /// <param name="seconds">Time since the last call.</param>
    public float Play(float seconds)
    {
        return _playback.Play(
            seconds,
            _settings.CellsPerSecond
        );
    }

    /// <summary>
    /// Skips to what the host has told last.
    /// </summary>
    public void Skip()
    {
        _playback.Skip();
    }

    /// <summary>
    /// Forgets all pieces and items, until the host tells about them.
    /// </summary>
    public void Clear()
    {
        _playback.Clear();
    }

    /// <summary>
    /// Shows an item come out of a building or a player's hands.
    /// </summary>
    /// <param name="belt">The piece it is on.</param>
    /// <param name="item">The item.</param>
    /// <param name="origin">Its place before, from the middle of the piece's cell.</param>
    private void OnAppeared(
        Belt belt,
        BeltItem item,
        System.Numerics.Vector3 origin
    )
    {
        if (!TownGrid.TryGetCentre(
            belt.Cell,
            out Vector3 centre
        ))
        {
            return;
        }

        Vector3 place = centre + new Vector3(
            origin.X,
            origin.Y,
            origin.Z
        );
        if (item == belt.OnTop || item.HasArrived)
        {
            _renderer.Hop(
                item,
                place
            );
        }
        else
        {
            _machines.SetPlaceTaken(
                belt.Cell,
                place
            );
        }
    }

    /// <summary>
    /// Takes note that the host has this mod too.
    /// </summary>
    private void OnConnected()
    {
        _hasFailed = false;
        ModPlugin.Logger.LogInfo("The host has this mod too, so the belts run here as they do there.");
    }

    /// <summary>
    /// Goes back to the player's own settings, and forgets the host's belts. A town of their own may be there already.
    /// </summary>
    private void OnDisconnected()
    {
        if (_network.IsCopy)
        {
            Clear();
        }

        _settings.Follow(new Dictionary<string, int>());
    }

    /// <summary>
    /// Takes in a message from the host.
    /// </summary>
    /// <param name="data">The message.</param>
    private void OnReceived(byte[] data)
    {
        if (CoopMessage.TryRead(
            data,
            out Dictionary<string, int> settings
        ))
        {
            _settings.Follow(settings);
        }
        else if (CoopMessage.TryRead(
            data,
            out BeltBatch batch
        ))
        {
            if (_network.IsCopy)
            {
                _playback.Add(batch);
            }
        }
        else if (!_hasFailed)
        {
            _hasFailed = true;
            ModPlugin.Logger.LogWarning("Could not read a message from the host, so items on the belts may be missing. Host and guests need the same version of this mod.");
        }
    }
}
