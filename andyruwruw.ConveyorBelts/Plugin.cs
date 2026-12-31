using System;
using BepInEx;
using BepInEx.Configuration;
using Core.Managers.Common;
using Core.Networking;
using Core.Player;
using Core.Saving;
using GoGoTownMods.ConveyorBelts.Core;
using GoGoTownMods.CustomPlaceables;
using GoGoTownMods.SaveData;
using GoGoTownMods.Shared;
using LaernuTrades.GGTModMenu;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Adds conveyor belts that carry items between buildings.
/// </summary>
[BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
[BepInDependency("laernutrades.gogotown.modcore")]
[BepInDependency("laernutrades.gogotown.modmenu", ">=1.0.2")]
[BepInDependency(SaveDataApi.Guid, ">=1.1.0")]
[BepInDependency(CustomPlaceablesApi.Guid, ">=1.1.0")]
[BepInProcess("GGT.exe")]
public sealed class Plugin : ModPlugin
{
    /// <summary>
    /// The longest time one frame can move items by, in seconds, so they don't skip ahead after a pause.
    /// </summary>
    private const float MaxFrameSeconds = 0.1f;

    /// <summary>
    /// The current settings.
    /// </summary>
    private ConveyorSettings _settings;

    /// <summary>
    /// Mod typed saved data for the current town.
    /// </summary>
    private SaveDataEntry<ConveyorData> _saved;

    /// <summary>
    /// The packages that unlock the pieces.
    /// </summary>
    private ConveyorPackages _packages;

    /// <summary>
    /// The running mod.
    /// </summary>
    public static Plugin Mod { get; private set; }

    /// <summary>
    /// Returns true once a town is loaded and the player is in it.
    /// </summary>
    private static bool IsTownLoaded()
    {
        LoadSaveManager saves = LoadSaveManager.Instance;
        PlayerManager players = PlayerManager.Instance;
        return saves != null && !saves.m_loading && players != null && players.HasLocalPrimaryPlayer;
    }

    /// <summary>
    /// The belts of the current town.
    /// </summary>
    public ConveyorTown Town { get; private set; }

    /// <summary>
    /// The pieces as props of the game.
    /// </summary>
    public ConveyorPieces Pieces { get; private set; }

    /// <summary>
    /// The game's Manage menu for pieces with settings.
    /// </summary>
    public PieceMenu Menu { get; private set; }

    /// <summary>
    /// Updates the packages and the belts for one frame.
    /// </summary>
    public void Tick()
    {
        _packages.UpdatePrices();
        if (!Town.IsRunning || !IsTownLoaded())
        {
            Town.Hide();
            return;
        }

        Town.Follow();
        if (!_settings.IsEnabled)
        {
            Town.Rest();
            return;
        }

        // A guest's belts stand still when the host's do, not when the guest's own game is paused.
        bool isPaused = !Town.IsGuest && TimeManager.Instance?.AppTime_Paused == true;
        Town.Tick(isPaused ? 0f : Math.Min(
            Town.IsGuest ? Time.unscaledDeltaTime : Time.deltaTime,
            MaxFrameSeconds
        ));
    }

    /// <summary>
    /// The mod's ID.
    /// </summary>
    protected override string Guid => PluginInfo.Guid;

    /// <summary>
    /// Title of the mod's page in the Mod Menu.
    /// </summary>
    protected override string MenuTitle => "CONVEYOR BELTS";

    /// <summary>
    /// Reads the settings from the config file.
    /// </summary>
    /// <param name="config">The mod's config file.</param>
    protected override void BindConfig(ConfigFile config)
    {
        _settings = new ConveyorSettings(config);
    }

    /// <summary>
    /// Adds the settings to the Mod Menu.
    /// </summary>
    /// <param name="page">The mod's page.</param>
    protected override void RegisterMenu(ModPage page)
    {
        _settings.AddTo(page);
    }

    /// <summary>
    /// Adds the pieces and packages to the game, and opens the mod's saved data.
    /// </summary>
    protected override void OnLoaded()
    {
        var items = new ItemCatalog();
        var look = new BeltLook();
        Pieces = new ConveyorPieces(
            _settings,
            items,
            look
        );
        Pieces.Register();
        _packages = new ConveyorPackages(
            Pieces,
            _settings.EgoPercent
        );
        _packages.Register();
        Town = new ConveyorTown(
            _settings,
            items,
            Pieces,
            look,
            SaveDataApi.OpenChannel(PluginInfo.Guid)
        );
        Menu = new PieceMenu(
            Pieces,
            items
        );
        Mod = this;
        _settings.Changed += Pieces.UpdatePrices;
        _saved = SaveDataApi.Open<ConveyorData>(PluginInfo.Guid);
        _saved.Loaded += OnWorldLoaded;
        _saved.Saving += OnSaving;
        AddComponent<ConveyorRunner>();
        Log.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} loaded.");
    }

    /// <summary>
    /// Stops the belts and no longer listens to settings, saves, and loads.
    /// </summary>
    protected override void OnUnloading()
    {
        Mod = null;
        _settings.Changed -= Pieces.UpdatePrices;
        _saved.Loaded -= OnWorldLoaded;
        _saved.Saving -= OnSaving;
        Town.Stop();
        Town.Hide();
    }

    /// <summary>
    /// Starts the belts of the town that was just loaded. For guests in online co-op, they run on the host's computer.
    ///
    /// Don't catch errors here. SaveData only keeps the town's stored data when it sees them.
    /// </summary>
    /// <param name="data">The town's mod saved data.</param>
    private void OnWorldLoaded(ConveyorData data)
    {
        if (NetworkState.IsOnlineCoopClient)
        {
            Town.StartAsGuest();
            return;
        }

        Town.Start(data);
        Log.LogInfo($"Town started. {data.Pieces.Count} conveyor pieces carry something.");
    }

    /// <summary>
    /// Stores the items on the pieces.
    /// </summary>
    /// <param name="data">The mod saved data to update.</param>
    private void OnSaving(ConveyorData data)
    {
        if (Town.IsRunning && !Town.IsGuest)
        {
            Town.Save(data);
        }
    }
}
