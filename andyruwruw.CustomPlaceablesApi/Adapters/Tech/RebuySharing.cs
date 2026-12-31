using System;
using System.Collections.Generic;
using System.Linq;
using Core.TechTree;
using GoGoTownMods.CustomPlaceables.BuildMenu;
using GoGoTownMods.CustomPlaceables.Core.Coop;
using GoGoTownMods.CustomPlaceables.Core.Tech;
using GoGoTownMods.SaveData;

namespace GoGoTownMods.CustomPlaceables.Tech;

/// <summary>
/// Lets guests in online co-op see how many of each prop are left, and buy more with EGO.
///
/// The host tells them the limits and prices of its town. A guest who buys something asks the host, who checks and pays
/// as for its own players.
/// </summary>
internal sealed class RebuySharing
{
    /// <summary>
    /// The time between two looks at what has changed, in milliseconds.
    /// </summary>
    private const long MillisecondsBetweenLooks = 250;

    /// <summary>
    /// Carries the messages.
    /// </summary>
    private readonly CoopChannel _channel;

    /// <summary>
    /// The offers of more props.
    /// </summary>
    private readonly PropRebuys _rebuys;

    /// <summary>
    /// The lists behind the build menu.
    /// </summary>
    private readonly BuildMenuLists _menu;

    /// <summary>
    /// The supplies as the guests know them, on the host.
    /// </summary>
    private readonly SupplyBoard _sent = new();

    /// <summary>
    /// The time to look again for something that has changed.
    /// </summary>
    private long _nextLook;

    /// <summary>
    /// Starts to listen to the other players.
    /// </summary>
    /// <param name="channel">Carries the messages.</param>
    /// <param name="rebuys">The offers of more props.</param>
    /// <param name="menu">The lists behind the build menu.</param>
    public RebuySharing(
        CoopChannel channel,
        PropRebuys rebuys,
        BuildMenuLists menu
    )
    {
        _channel = channel;
        _rebuys = rebuys;
        _menu = menu;
        _channel.GuestJoined += Welcome;
        _channel.ReceivedFromGuest += Sell;
        _channel.ReceivedFromHost += TakeIn;
        _channel.Disconnected += rebuys.FromHost.Clear;
    }

    /// <summary>
    /// Buys more of a prop, or asks the host to. Nothing happens when the player may not or can't.
    /// </summary>
    /// <param name="playerId">The actor ID of the player who buys it, on this computer.</param>
    /// <param name="entry">The offer of a mod.</param>
    public void Buy(
        int playerId,
        TechTreeRebuySO.Entry entry
    )
    {
        string key = _rebuys.KeyOf(entry);
        if (_channel.IsConnected)
        {
            _channel.SendToHost(CoopText.Write(new RebuyRequest
            {
                PlayerId = playerId,
                Prop = key,
            }));
        }
        else
        {
            Pay(
                playerId,
                key
            );
        }
    }

    /// <summary>
    /// Tells guests what has changed, every frame.
    /// </summary>
    public void Tick()
    {
        long now = Environment.TickCount64;
        if (_channel.Guests.Count > 0 && now >= _nextLook)
        {
            _nextLook = now + MillisecondsBetweenLooks;
            Share();
        }
    }

    /// <summary>
    /// Forgets the last town.
    /// </summary>
    public void Start()
    {
        _sent.Clear();
        _rebuys.FromHost.Clear();
    }

    /// <summary>
    /// Pays for more of a prop on the host's computer, and shows it to everyone.
    /// </summary>
    /// <param name="playerId">The actor ID of the player who buys it.</param>
    /// <param name="key">The key of the prop.</param>
    private void Pay(
        int playerId,
        string key
    )
    {
        if (_rebuys.TryPay(
            playerId,
            key
        ))
        {
            // The menus read the new number as soon as they hear about it.
            _menu.Refresh();
            _rebuys.Announce(key);
            Share();
        }
    }

    /// <summary>
    /// Sends all guests what has changed.
    /// </summary>
    private void Share()
    {
        foreach (Dictionary<string, PropSupply> message in _sent.Update(_rebuys.Supplies()))
        {
            _channel.SendToGuests(CoopText.Write(message));
        }
    }

    /// <summary>
    /// Sends a guest who has just joined everything.
    /// </summary>
    /// <param name="guest">The guest.</param>
    private void Welcome(CoopGuest guest)
    {
        Share();
        foreach (Dictionary<string, PropSupply> message in _sent.All())
        {
            _channel.Send(
                guest,
                CoopText.Write(message)
            );
        }
    }

    /// <summary>
    /// Buys more of a prop for a guest.
    /// </summary>
    /// <param name="guest">The guest.</param>
    /// <param name="data">Their <see cref="RebuyRequest"/>.</param>
    private void Sell(
        CoopGuest guest,
        byte[] data
    )
    {
        RebuyRequest request = CoopText.Read<RebuyRequest>(data);
        if (request?.Prop != null && guest.HasPlayer(request.PlayerId))
        {
            Pay(
                request.PlayerId,
                request.Prop
            );
        }
    }

    /// <summary>
    /// Takes in what has changed in the host's town, and updates the open menus of a guest.
    /// </summary>
    /// <param name="data">The host's message.</param>
    private void TakeIn(byte[] data)
    {
        Dictionary<string, PropSupply> message = CoopText.Read<Dictionary<string, PropSupply>>(data);
        if (message == null || message.Values.Any(supply => supply == null))
        {
            return;
        }

        List<string> bought = _rebuys.FromHost.Take(message);
        _rebuys.Refresh();
        _menu.Refresh();
        bought.ForEach(_rebuys.Announce);
    }
}
