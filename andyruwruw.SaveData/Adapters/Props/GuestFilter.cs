using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Networking;
using GoGoTownMods.SaveData.Core.Props;

namespace GoGoTownMods.SaveData.Props;

/// <summary>
/// Decides on the host which actors the game may send to a guest.
///
/// Objects of mods are held back until the guest has said that they have the same types. Then the game gets the held
/// back calls again and sends the objects itself. Guests without the mods never hear of them.
/// </summary>
internal sealed class GuestFilter
{
    /// <summary>
    /// The number of ticks between two checks whether held back items were moved, about half a second.
    /// </summary>
    private const int TicksPerCheck = 30;

    /// <summary>
    /// The props mods added.
    /// </summary>
    private readonly ModdedProps _props;

    /// <summary>
    /// The actors held back from each guest, by the address of the game's sender for them.
    /// </summary>
    private readonly Dictionary<IntPtr, GuestActors> _guests = new();

    /// <summary>
    /// The ticks since the last check whether held back items were moved.
    /// </summary>
    private int _ticks;

    /// <summary>
    /// Starts without guests.
    /// </summary>
    /// <param name="props">The props mods added.</param>
    public GuestFilter(ModdedProps props)
    {
        _props = props;
    }

    /// <summary>
    /// Makes the calls to the game that were held back.
    /// </summary>
    /// <param name="guest">The game's sender for the guest.</param>
    /// <param name="released">The actors to send. Those that are gone by now are left out.</param>
    private static void Send(
        NetworkComponents guest,
        List<WithheldActor> released
    )
    {
        foreach (WithheldActor actor in released.Where(actor => ActorManager.Instance.HasActor(actor.Id)))
        {
            guest.AddActor(
                actor.Id,
                actor.IsLocalPlayer,
                actor.IsInterpolated
            );
            foreach (int component in actor.Components)
            {
                guest.AddNewComponent(
                    actor.Id,
                    (SerializedComponentId)component
                );
            }
        }
    }

    /// <summary>
    /// Whether the game may tell a guest about an actor now. If not, that is made up for later.
    /// </summary>
    /// <param name="guest">The game's sender for the guest.</param>
    /// <param name="actorId">The actor's ID.</param>
    /// <param name="isLocalPlayer">What the game passes along, needed again later.</param>
    /// <param name="isInterpolated">What the game passes along, needed again later.</param>
    public bool MaySend(
        NetworkComponents guest,
        int actorId,
        bool isLocalPlayer,
        bool isInterpolated
    )
    {
        ModdedProp modded = NetworkState.IsOnlineCoopHost ? _props.OwnerOf(actorId) : null;
        if (modded == null)
        {
            return true;
        }

        if (!_guests.TryGetValue(
            guest.Pointer,
            out GuestActors actors
        ))
        {
            actors = new GuestActors();
            _guests[guest.Pointer] = actors;
        }

        return !actors.TryWithhold(new WithheldActor
        {
            Id = actorId,
            Type = modded.Key,
            IsPart = !ActorManager.Instance.TryGetActor(
                actorId,
                out Actor actor
            ) || _props.MadeFor(actor) == null,
            IsLocalPlayer = isLocalPlayer,
            IsInterpolated = isInterpolated,
        });
    }

    /// <summary>
    /// Whether the game may tell a guest about a new component. If not, that is made up for later.
    /// </summary>
    /// <param name="guest">The game's sender for the guest.</param>
    /// <param name="actorId">The actor's ID.</param>
    /// <param name="component">The component's number.</param>
    public bool MaySendComponent(
        NetworkComponents guest,
        int actorId,
        SerializedComponentId component
    )
    {
        return Of(guest)?.TryWithholdComponent(
            actorId,
            (int)component
        ) != true;
    }

    /// <summary>
    /// Whether the game may tell a guest that a component changed.
    /// </summary>
    /// <param name="guest">The game's sender for the guest.</param>
    /// <param name="actorId">The actor's ID.</param>
    public bool MaySendChange(
        NetworkComponents guest,
        int actorId
    )
    {
        return Of(guest)?.IsWithheld(actorId) != true;
    }

    /// <summary>
    /// Whether the game may tell a guest that a component is gone.
    /// </summary>
    /// <param name="guest">The game's sender for the guest.</param>
    /// <param name="actorId">The actor's ID.</param>
    /// <param name="component">The component's number.</param>
    public bool MaySendRemoval(
        NetworkComponents guest,
        int actorId,
        SerializedComponentId component
    )
    {
        return Of(guest)?.TryForgetComponent(
            actorId,
            (int)component
        ) != true;
    }

    /// <summary>
    /// Keeps the game from telling a guest that actors are gone they never heard of.
    /// </summary>
    /// <param name="guest">The guest's connection.</param>
    public void DropDestroyed(ServerManager.ConnectionInfo guest)
    {
        GuestActors actors = Of(guest.NetworkComps);
        if (actors == null || guest.DestroyedActors.Count == 0)
        {
            return;
        }

        foreach (int actorId in actors.Withheld.Where(actorId => guest.DestroyedActors.Remove(actorId)).ToList())
        {
            actors.Forget(actorId);
        }
    }

    /// <summary>
    /// Lets the game send a guest everything of the types they have.
    /// </summary>
    /// <param name="guest">The guest's connection.</param>
    /// <param name="types">The keys of the types they have.</param>
    public void Release(
        ServerManager.ConnectionInfo guest,
        IEnumerable<string> types
    )
    {
        NetworkComponents sender = guest.NetworkComps;
        if (!_guests.TryGetValue(
            sender.Pointer,
            out GuestActors actors
        ))
        {
            actors = new GuestActors();
            _guests[sender.Pointer] = actors;
        }

        Send(
            sender,
            actors.Release(types)
        );
    }

    /// <summary>
    /// Forgets guests who left, and sends the others the items that were taken out of objects they don't know.
    /// </summary>
    public void Tick()
    {
        if (_guests.Count == 0)
        {
            return;
        }

        _ticks = (_ticks + 1) % TicksPerCheck;
        var connected = new HashSet<IntPtr>();
        Il2CppSystem.Collections.Generic.List<ServerManager.ConnectionInfo> connections =
            NetworkState.IsOnlineCoopHost ? ServerManager.Instance?.Connections : null;
        for (int i = 0; connections != null && i < connections.Count; i++)
        {
            NetworkComponents sender = connections[i].NetworkComps;
            connected.Add(sender.Pointer);
            if (_ticks == 0 && _guests.TryGetValue(
                sender.Pointer,
                out GuestActors actors
            ))
            {
                Send(
                    sender,
                    actors.ReleaseMoved(
                        actorId => ActorManager.Instance.HasActor(actorId),
                        actorId => _props.OwnerOf(actorId)?.Key
                    )
                );
            }
        }

        foreach (IntPtr gone in _guests.Keys.Where(guest => !connected.Contains(guest)).ToList())
        {
            _guests.Remove(gone);
        }
    }

    /// <summary>
    /// Finds what is held back from a guest, or returns null when nothing ever was.
    /// </summary>
    /// <param name="guest">The game's sender for the guest.</param>
    private GuestActors Of(NetworkComponents guest)
    {
        return _guests.Count > 0 && _guests.TryGetValue(
            guest.Pointer,
            out GuestActors actors
        ) ? actors : null;
    }
}
