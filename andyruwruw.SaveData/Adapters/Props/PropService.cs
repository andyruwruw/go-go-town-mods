using System;
using System.Collections.Generic;
using Core.Actors.Types;
using Core.Networking;
using Core.Player;
using Core.Saving;
using Core.Sim;
using GoGoTownMods.SaveData.Core;
using GoGoTownMods.SaveData.Core.Props;

namespace GoGoTownMods.SaveData.Props;

/// <summary>
/// Connects the props mods add with the game's assets, saves, towns, and guests.
/// </summary>
internal sealed class PropService : ITownFiller
{
    /// <summary>
    /// Says when a town is loaded, saved, and left.
    /// </summary>
    private readonly SaveLifecycle _lifecycle;

    /// <summary>
    /// Stores what stands in the town.
    /// </summary>
    private readonly EntryRegistry _entries;

    /// <summary>
    /// The mods whose objects are already stored.
    /// </summary>
    private readonly HashSet<string> _mods = new(StringComparer.Ordinal);

    /// <summary>
    /// Whether this player is a guest in someone's town.
    /// </summary>
    private bool _isGuest;

    /// <summary>
    /// Connects to saving and loading.
    /// </summary>
    /// <param name="lifecycle">Says when a town is loaded, saved, and left.</param>
    /// <param name="entries">Stores what stands in the town.</param>
    public PropService(
        SaveLifecycle lifecycle,
        EntryRegistry entries
    )
    {
        _lifecycle = lifecycle;
        _entries = entries;
        Modded = new ModdedProps(lifecycle.Log);
        Actors = new ActorKeeper(
            Modded,
            lifecycle.Log
        );
        Guests = new GuestFilter(Modded);
        lifecycle.Filler = this;
        lifecycle.WorldChanging += Actors.Stop;
    }

    /// <summary>
    /// Whether a town is loaded and running.
    /// </summary>
    private static bool IsTownOnScreen()
    {
        LoadSaveManager saves = LoadSaveManager.Instance;
        PlayerManager players = PlayerManager.Instance;
        return saves != null && !saves.m_loading && players != null && players.HasLocalPrimaryPlayer;
    }

    /// <summary>
    /// The props mods added.
    /// </summary>
    public ModdedProps Modded { get; }

    /// <summary>
    /// The placed actors of those props in the running town.
    /// </summary>
    public ActorKeeper Actors { get; }

    /// <summary>
    /// Holds actors back from guests who don't have their props.
    /// </summary>
    public GuestFilter Guests { get; }

    /// <summary>
    /// Adds a prop, and stores everything of the mod that stands in a town.
    /// </summary>
    /// <param name="modId">The mod's GUID.</param>
    /// <param name="id">The prop's ID, unique within the mod.</param>
    /// <param name="create">Makes the type.</param>
    public ModdedProp Register(
        string modId,
        string id,
        Func<PropActorType> create
    )
    {
        var modded = new ModdedProp(
            modId,
            id,
            create
        );
        Modded.Add(modded);
        if (_mods.Add(modId))
        {
            SaveDataEntry<ActorsData> entry = _entries.Open<ActorsData>(
                modId,
                ActorsData.Key,
                null
            );
            entry.Saving += data => Actors.HoldOut(
                modId,
                data,
                entry.HoldOut
            );
            entry.Loaded += data => Actors.Start(
                modId,
                data
            );
        }

        return modded;
    }

    /// <summary>
    /// Adds the props once the game is ready, and creates stored actors once a town is.
    /// </summary>
    public void Tick()
    {
        if (!_lifecycle.CanHoldOut)
        {
            // Without the save hook, these objects would end up in the game's own save.
            return;
        }

        Modded.Tick();
        if (!Modded.IsListed)
        {
            return;
        }

        FollowSession();
        Guests.Tick();
        CreateWaiting();
    }

    /// <summary>
    /// Whether a mod adds props.
    /// </summary>
    /// <param name="modId">The mod's GUID.</param>
    public bool IsOwner(string modId)
    {
        return _mods.Contains(modId);
    }

    /// <summary>
    /// Creates the stored actors of a town that was just loaded, before mods without props hear about it.
    /// </summary>
    public void Fill()
    {
        if (_lifecycle.CanHoldOut && Modded.IsListed)
        {
            FollowSession();
            CreateWaiting();
        }
    }

    /// <summary>
    /// Creates stored actors that are not there yet, once their town is on screen.
    /// </summary>
    private void CreateWaiting()
    {
        if (Actors.IsWaiting && !_isGuest && IsTownOnScreen())
        {
            SimManager.WaitForSimWindow();
            Actors.Tick();
        }
    }

    /// <summary>
    /// Turns the props off when this player joins someone's town, until the host says which ones they have too.
    /// </summary>
    private void FollowSession()
    {
        if (_isGuest == NetworkState.IsOnlineCoopClient)
        {
            return;
        }

        _isGuest = !_isGuest;
        if (_isGuest)
        {
            Modded.UseNumbers(new Dictionary<string, int>());
        }
        else
        {
            Modded.UseOwnNumbers();
        }
    }
}
