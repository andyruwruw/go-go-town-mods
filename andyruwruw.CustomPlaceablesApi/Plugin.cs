using System;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using GoGoTownMods.CustomPlaceables.Assets;
using GoGoTownMods.CustomPlaceables.Core.Saving;
using GoGoTownMods.CustomPlaceables.Patches;
using GoGoTownMods.SaveData;
using HarmonyLib;
using LaernuTrades.GGTModMenu;

namespace GoGoTownMods.CustomPlaceables;

/// <summary>
/// Lets mods add props players can build, as the game's own <c>PropActorType</c>.
/// </summary>
[BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
[BepInDependency("laernutrades.gogotown.modcore")]
[BepInDependency("laernutrades.gogotown.modmenu", ">=1.0.2")]
[BepInDependency(SaveDataApi.Guid, ">=1.2.0")]
[BepInProcess("GGT.exe")]
public sealed class Plugin : BasePlugin
{
    /// <summary>
    /// Holds all of this mod's patches.
    /// </summary>
    private Harmony _harmony;

    /// <summary>
    /// The saved data of the town being played.
    /// </summary>
    private SaveDataEntry<PlaceablesData> _saved;

    /// <summary>
    /// Adds a tab with the props of all mods to the build menu. Mods can also put their props into the game's own menus
    /// and into menus of their own, which doesn't need this.
    /// </summary>
    /// <value>
    /// True to show the tab. Defaults to <c>false</c>.
    /// </value>
    private ConfigEntry<bool> _showModdedObjectsTab;

    /// <summary>
    /// Logging tool for this mod.
    /// </summary>
    internal static ManualLogSource Logger { get; private set; }

    /// <summary>
    /// Handles the props mods register.
    /// </summary>
    internal static PlaceablesService Service { get; private set; }

    /// <summary>
    /// The pictures and models of mods.
    /// </summary>
    internal static ModAssets Assets => Service.Assets;

    /// <summary>
    /// Starts the mod when BepInEx loads it. The game's own objects don't exist yet.
    /// </summary>
    public override void Load()
    {
        Logger = Log;
        _showModdedObjectsTab = Config.Bind(
            "BuildMenu",
            "ShowModdedObjectsTab",
            false,
            "Show a MODDED OBJECTS tab in the build menu, with everything your mods add to it. What a mod puts into another menu is there either way."
        );
        ModMenuApi.RegisterPage(
            PluginInfo.Guid,
            "CUSTOM PLACEABLES API"
        ).AddToggle(
            "show_modded_objects_tab",
            "MODDED OBJECTS TAB",
            _showModdedObjectsTab
        );

        Service = new PlaceablesService(
            () => _showModdedObjectsTab.Value,
            SaveDataApi.OpenChannel(PluginInfo.Guid)
        );
        ApplyPatches();
        _saved = SaveDataApi.Open<PlaceablesData>(PluginInfo.Guid);
        _saved.Loaded += OnWorldLoaded;
        _saved.Saving += OnSaving;
        AddComponent<PlaceablesRunner>();
        Log.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} loaded.");
    }

    /// <summary>
    /// Removes the mod's patches when BepInEx unloads it.
    /// </summary>
    public override bool Unload()
    {
        _harmony.UnpatchSelf();
        _saved.Loaded -= OnWorldLoaded;
        _saved.Saving -= OnSaving;
        return true;
    }

    /// <summary>
    /// Applies the patches by group. When one of a group fails, only that part of the mod is off.
    /// </summary>
    private void ApplyPatches()
    {
        _harmony = new Harmony(PluginInfo.Guid);
        TryPatch(typeof(SettingsPagePatch));
        Service.Works = MenuTextPatches.All.Concat(AssetPatches.All).All(TryPatch);
        if (!Service.Works)
        {
            Log.LogError("Props of mods don't work with this version of the game. Those that are already in a town stay in its mod data and come back once this mod works again.");
            return;
        }

        if (!BuildMenuPatches.All.All(TryPatch))
        {
            Log.LogError("Menus of mods are not in the build menu. What mods put into the game's own menus is not affected.");
        }

        Service.Tech.Works = TechPatches.All.All(TryPatch);
        Service.Rebuys.Works = RebuyPatches.All.All(TryPatch);
        if (!Service.Rebuys.Works)
        {
            Log.LogError("More of mods' props can't be bought with this version of the game, so there is no limit on them.");
        }
    }

    /// <summary>
    /// Applies one patch, or returns false when the game no longer has what it patches.
    /// </summary>
    /// <param name="patchClass">A class with a HarmonyPatch attribute.</param>
    private bool TryPatch(Type patchClass)
    {
        try
        {
            _harmony.CreateClassProcessor(patchClass).Patch();
            return true;
        }
        catch (Exception ex)
        {
            Log.LogError($"Patch {patchClass.Name} failed and is disabled: {ex.GetBaseException().Message}");
            return false;
        }
    }

    /// <summary>
    /// Takes over the packages bought in the town that just started.
    /// </summary>
    /// <param name="data">The town's saved data.</param>
    private void OnWorldLoaded(PlaceablesData data)
    {
        Service.Start(data);
    }

    /// <summary>
    /// Takes our tech packages out of the game while it saves.
    /// </summary>
    /// <param name="data">The town's saved data, which is always up to date.</param>
    private void OnSaving(PlaceablesData data)
    {
        Service.Tech.HoldOut(_saved.HoldOut);
    }
}
