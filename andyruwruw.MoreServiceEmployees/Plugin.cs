using System;
using BepInEx;
using BepInEx.Configuration;
using GoGoTownMods.SaveData;
using GoGoTownMods.Shared;
using LaernuTrades.GGTModMenu;

namespace GoGoTownMods.MoreServiceEmployees;

/// <summary>
/// Adds worker slots to maintenance and courier buildings.
/// </summary>
[BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
[BepInDependency("laernutrades.gogotown.modcore")]
[BepInDependency("laernutrades.gogotown.modmenu", ">=1.0.2")]
[BepInDependency(SaveDataApi.Guid, ">=1.0.0")]
[BepInProcess("GGT.exe")]
public sealed class Plugin : ModPlugin
{
    /// <summary>
    /// The most extra slots a building can have.
    /// </summary>
    public const int MaxExtraSlots = 5;

    /// <summary>
    /// How many worker slots each maintenance and courier building gets on top of its own. Lowering it unassigns the
    /// workers in the removed slots.
    /// </summary>
    /// <value>
    /// Slots per building, 0 to 5. Defaults to <c>2</c>.
    /// </value>
    private ConfigEntry<int> _extraSlots;

    /// <summary>
    /// Hires and unassigns the workers in extra slots.
    /// </summary>
    private ExtraSlotAssignments _assignments;

    /// <summary>
    /// Keeps extra slots out of the game's saves, and stores who works in them.
    /// </summary>
    private ServiceSlotsSave _save;

    /// <summary>
    /// The running mod.
    /// </summary>
    public static Plugin Mod { get; private set; }

    /// <summary>
    /// The extra slots of all service buildings.
    /// </summary>
    public ServiceSlotManager Slots { get; } = new();

    /// <summary>
    /// Finds the service buildings, applies the setting, and restores waiting workers.
    /// </summary>
    public void Tick()
    {
        if (!Slots.TryDiscover())
        {
            return;
        }

        Slots.ApplyCount(
            DesiredCount,
            _assignments
        );
        _save.TryRestorePending();
    }

    /// <summary>
    /// The mod's BepInEx GUID.
    /// </summary>
    protected override string Guid => PluginInfo.Guid;

    /// <summary>
    /// The title of the mod's page in the Mod Menu.
    /// </summary>
    protected override string MenuTitle => "MORE SERVICE EMPLOYEES";

    /// <summary>
    /// The number of extra slots to add, or 0 when SaveData can't keep them out of saves.
    /// </summary>
    private int DesiredCount => SaveDataApi.CanHoldOut ? Math.Clamp(
        _extraSlots.Value,
        0,
        MaxExtraSlots
    ) : 0;

    /// <summary>
    /// Reads the settings from the config file.
    /// </summary>
    /// <param name="config">The mod's config file.</param>
    protected override void BindConfig(ConfigFile config)
    {
        _extraSlots = config.Bind(
            "Slots",
            "ExtraSlotsPerBuilding",
            2,
            new ConfigDescription(
                "Extra worker slots on each maintenance and courier building. Lowering it unassigns workers from the removed slots.",
                new AcceptableValueRange<int>(
                    0,
                    MaxExtraSlots
                )
            )
        );
    }

    /// <summary>
    /// Adds the settings to the Mod Menu.
    /// </summary>
    /// <param name="page">The mod's page.</param>
    protected override void RegisterMenu(ModPage page)
    {
        page.AddSlider(
            "extra_slots",
            "EXTRA SLOTS PER BUILDING",
            _extraSlots,
            0,
            MaxExtraSlots
        );
    }

    /// <summary>
    /// Opens the mod saved data and starts the runner.
    /// </summary>
    protected override void OnLoaded()
    {
        if (!SaveDataApi.CanHoldOut)
        {
            Log.LogError("Extra slots are off: SaveData can't keep them out of saves with this version of the game.");
        }

        _assignments = new ExtraSlotAssignments(Slots);
        _save = new ServiceSlotsSave(
            Slots,
            _assignments
        );
        Mod = this;
        AddComponent<SlotRunner>();
        Log.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} loaded; {DesiredCount} extra slots per service building.");
    }

    /// <summary>
    /// Closes the mod saved data.
    /// </summary>
    protected override void OnUnloading()
    {
        _save?.Close();
        Mod = null;
    }
}
