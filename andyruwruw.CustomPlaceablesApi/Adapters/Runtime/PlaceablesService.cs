using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors.Types;
using Core.Assets;
using Core.Common;
using Core.Networking;
using Core.Player;
using Core.Saving;
using Core.TechTree;
using GoGoTownMods.CustomPlaceables.Assets;
using GoGoTownMods.CustomPlaceables.BuildMenu;
using GoGoTownMods.CustomPlaceables.Core.Saving;
using GoGoTownMods.CustomPlaceables.Props;
using GoGoTownMods.CustomPlaceables.Tech;
using GoGoTownMods.SaveData;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace GoGoTownMods.CustomPlaceables;

/// <summary>
/// Adds the props mods register to the game, and offers them in the build menu and the Tech app.
/// </summary>
internal sealed class PlaceablesService
{
    /// <summary>
    /// Raised once, when the props of all mods are in the game.
    /// </summary>
    public event Action PropsAdded;

    /// <summary>
    /// Every prop mods registered.
    /// </summary>
    private readonly List<RegisteredProp> _props = new();

    /// <summary>
    /// The props of the game to copy from.
    /// </summary>
    private readonly PlainProps _plain = new();

    /// <summary>
    /// Whether <see cref="PropsAdded"/> was raised.
    /// </summary>
    private bool _areAdded;

    /// <summary>
    /// Starts without props.
    /// </summary>
    /// <param name="isTabTurnedOn">Whether the player wants the MODDED OBJECTS tab.</param>
    /// <param name="channel">Carries messages between host and guests.</param>
    public PlaceablesService(
        Func<bool> isTabTurnedOn,
        CoopChannel channel
    )
    {
        Categories = new CategoryBook(Texts);
        Factory = new PropFactory(
            _plain,
            Categories,
            Texts
        );
        Tech = new TechPackages(
            _props,
            Texts
        );
        Rebuys = new PropRebuys(
            _props,
            Tech
        );
        Menu = new BuildMenuLists(
            _props,
            Categories,
            Tech,
            Rebuys,
            isTabTurnedOn
        );
        Sharing = new RebuySharing(
            channel,
            Rebuys,
            Menu
        );
    }

    /// <summary>
    /// True when the game is not loading and this machine's main player is in the world.
    /// </summary>
    private static bool IsTownOnScreen()
    {
        LoadSaveManager saves = LoadSaveManager.Instance;
        PlayerManager players = PlayerManager.Instance;
        return saves != null && !saves.m_loading && players != null && players.HasLocalPrimaryPlayer;
    }

    /// <summary>
    /// Whether the game has loaded its assets.
    /// </summary>
    private static bool HasAssets()
    {
        AssetManager assets = AssetManager.Instance;
        return assets != null && assets.IsDone && assets.m_soToIndex != null && assets.m_soToIndex.Count > 0;
    }

    /// <summary>
    /// The texts this mod shows in the game's menus.
    /// </summary>
    public MenuTexts Texts { get; } = new();

    /// <summary>
    /// The pictures and models of mods.
    /// </summary>
    public ModAssets Assets { get; } = new();

    /// <summary>
    /// The menus and groups of the build menu.
    /// </summary>
    public CategoryBook Categories { get; }

    /// <summary>
    /// Makes props for mods to fill in.
    /// </summary>
    public PropFactory Factory { get; }

    /// <summary>
    /// The lists behind the build menu.
    /// </summary>
    public BuildMenuLists Menu { get; }

    /// <summary>
    /// The packages in the Tech app that unlock props.
    /// </summary>
    public TechPackages Tech { get; }

    /// <summary>
    /// The offers of more props for EGO.
    /// </summary>
    public PropRebuys Rebuys { get; }

    /// <summary>
    /// Shares limits and offers with guests in online co-op.
    /// </summary>
    public RebuySharing Sharing { get; }

    /// <summary>
    /// Whether the game can show the names, pictures, and models of mods. If not, no props are made.
    /// </summary>
    public bool Works { get; set; }

    /// <summary>
    /// Whether the game has loaded its assets, so mods can use them.
    /// </summary>
    public bool IsReady { get; private set; }

    /// <summary>
    /// This service, for everything that needs the game's assets. Throws when they are not there yet.
    /// </summary>
    public PlaceablesService Ready => IsReady ? this : throw new InvalidOperationException("The game has not loaded its assets yet. Only call this in the functions you give to RegisterProp and RegisterPackage, or later.");

    /// <summary>
    /// Registers a prop, or throws when its ID is missing or taken.
    /// </summary>
    /// <param name="modId">The mod's GUID.</param>
    /// <param name="id">The prop's ID.</param>
    /// <param name="create">Makes the prop's type.</param>
    /// <param name="isUnlocked">The mod's own condition, or null.</param>
    public ModdedProp RegisterProp(
        string modId,
        string id,
        Func<PropActorType> create,
        Func<bool> isUnlocked
    )
    {
        var prop = new RegisteredProp(
            $"{modId}/{id}",
            isUnlocked
        );
        prop.Registration = SaveDataApi.RegisterProp(
            modId,
            id,
            () => Create(
                prop,
                create
            )
        );
        _props.Add(prop);
        return prop.Registration;
    }

    /// <summary>
    /// Finds an asset of the game, or logs all names and throws when there is none of that name.
    /// </summary>
    /// <typeparam name="T">The game's class for it.</typeparam>
    /// <param name="name">The asset's name, in upper or lower case.</param>
    public T Find<T>(string name)
        where T : ScriptableObjectWithGUID
    {
        List<UnityEngine.Object> assets = Resources.FindObjectsOfTypeAll(Il2CppType.Of<T>()).ToList();
        UnityEngine.Object found = assets.Find(asset => string.Equals(
            asset.name,
            name,
            StringComparison.OrdinalIgnoreCase
        ));
        if (found == null)
        {
            Plugin.Logger.LogWarning($"The names for Find<{typeof(T).Name}>: {string.Join(", ", assets.Select(asset => asset.name).Distinct().OrderBy(known => known, StringComparer.Ordinal))}");
            throw new ArgumentException($"The game has no {typeof(T).Name} '{name}'.");
        }

        return found.Cast<T>();
    }

    /// <summary>
    /// Gets everything ready for the town that just started.
    /// </summary>
    /// <param name="data">The town's saved data.</param>
    public void Start(PlaceablesData data)
    {
        PlaceablesData own = NetworkState.IsOnlineCoopClient ? null : data;
        Menu.Start();
        Tech.Start(own);
        Rebuys.Start(own);
        Sharing.Start();
    }

    /// <summary>
    /// Buys more of a mod's prop, or returns false for an offer of the game.
    /// </summary>
    /// <param name="playerId">The actor ID of the player who buys it.</param>
    /// <param name="entry">The offer the player chose.</param>
    public bool TryRebuy(
        int playerId,
        TechTreeRebuySO.Entry entry
    )
    {
        if (!Rebuys.IsOurs(entry))
        {
            return false;
        }

        Sharing.Buy(
            playerId,
            entry
        );
        return true;
    }

    /// <summary>
    /// Finishes the props once the game has them all, then follows what the town has unlocked, every frame.
    /// </summary>
    public void Tick()
    {
        // Mods without props use texts and pictures too.
        if (!IsReady && Works && HasAssets())
        {
            Prepare();
        }

        // SaveData adds all props within one frame.
        if (!_areAdded && _props.Any(prop => prop.Type != null))
        {
            _areAdded = true;
            FillInFromMenus();
            Tech.Make(Assets.StartFor);
            RaisePropsAdded();
        }

        if (IsTownOnScreen())
        {
            Tech.Refresh();
            Rebuys.Refresh();
            Menu.Refresh();
            Sharing.Tick();
        }
    }

    /// <summary>
    /// Reads what the game has, before mods use it.
    /// </summary>
    private void Prepare()
    {
        _plain.Read();
        Categories.Read();
        IsReady = true;
    }

    /// <summary>
    /// Has a mod make its prop, and fills in what it left out.
    /// </summary>
    /// <param name="prop">The prop.</param>
    /// <param name="create">Makes the prop's type.</param>
    private PropActorType Create(
        RegisteredProp prop,
        Func<PropActorType> create
    )
    {
        if (!Works)
        {
            throw new InvalidOperationException("Props of mods don't work with this version of the game.");
        }

        if (!IsReady)
        {
            Prepare();
        }

        Assets.StartFor($"prop/{prop.Key}");
        PropActorType type = create();
        if (type != null)
        {
            Factory.Complete(
                prop.Registration.Id,
                type
            );
        }

        return type;
    }

    /// <summary>
    /// Fills in what props take from their menus, in the order the props were registered.
    /// </summary>
    private void FillInFromMenus()
    {
        foreach (RegisteredProp prop in _props.Where(prop => prop.Type != null))
        {
            try
            {
                Factory.FillInFromMenu(prop.Type);
            }
            catch (Exception ex)
            {
                Plugin.Logger.LogError($"{prop.Key}: its pictures could not be filled in. {ex}");
            }
        }
    }

    /// <summary>
    /// Raises <see cref="PropsAdded"/>, so that an error in one mod doesn't stop the others.
    /// </summary>
    private void RaisePropsAdded()
    {
        foreach (Action handler in PropsAdded?.GetInvocationList().Cast<Action>() ?? Enumerable.Empty<Action>())
        {
            try
            {
                handler();
            }
            catch (Exception ex)
            {
                Plugin.Logger.LogError($"A mod's PropsAdded handler failed. {ex}");
            }
        }
    }
}
