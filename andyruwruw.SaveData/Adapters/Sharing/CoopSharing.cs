using System;
using GoGoTownMods.SaveData.Core.Sharing;
using GoGoTownMods.SaveData.Props;
using GoGoTownMods.SaveData.Towns;

namespace GoGoTownMods.SaveData.Sharing;

/// <summary>
/// Handles online co-op: guests with the same mods see their objects in the host's town, those mods can talk to each
/// other, and guests can save that town as their own.
///
/// A machine is either the host (<see cref="HostLink"/>) or a guest (<see cref="GuestLink"/>).
/// </summary>
internal sealed class CoopSharing
{
    /// <summary>
    /// The end that is used while this machine hosts.
    /// </summary>
    private readonly HostLink _host;

    /// <summary>
    /// Creates both ends, which wait until this machine hosts or joins an online game.
    /// </summary>
    /// <param name="props">The props mods added, and their objects in this town.</param>
    /// <param name="channels">The channels of other mods.</param>
    /// <param name="settings">The player's settings, read every frame.</param>
    /// <param name="log">The log to write problems to.</param>
    public CoopSharing(
        PropService props,
        ChannelHub channels,
        SaveDataSettings settings,
        ISaveDataLog log
    )
    {
        var towns = new GameTowns(log);
        _host = new HostLink(
            props,
            towns,
            channels,
            settings,
            log
        );
        Guest = new GuestLink(
            props.Modded,
            towns,
            channels,
            settings,
            log
        );
        ImportButton = new ImportButton(Guest);
    }

    /// <summary>
    /// The end that is used while this machine is a guest.
    /// </summary>
    public GuestLink Guest { get; }

    /// <summary>
    /// The button a guest imports the host's town with.
    /// </summary>
    public ImportButton ImportButton { get; }

    /// <summary>
    /// Sends and receives messages, and updates the import button's text, every frame.
    /// </summary>
    public void Tick()
    {
        long now = Environment.TickCount64;
        _host.Update(now);
        Guest.Update(now);
        ImportButton.Tick(now);
    }
}
