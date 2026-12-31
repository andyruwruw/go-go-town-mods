using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using GoGoTownMods.ConveyorBelts.Core;
using GoGoTownMods.Shared;
using LaernuTrades.GGTModMenu;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// The player's settings and their page in the Mod Menu.
/// </summary>
public sealed class ConveyorSettings
{
    /// <summary>
    /// The slowest overall speed, in percent of one cell per second.
    /// </summary>
    private const int MinOverallPercent = 25;

    /// <summary>
    /// The fastest overall speed, in percent of one cell per second.
    /// </summary>
    private const int MaxOverallPercent = 500;

    /// <summary>
    /// The slowest speed of a piece, in percent of the overall speed.
    /// </summary>
    private const int MinSpeedPercent = 25;

    /// <summary>
    /// The fastest speed of a piece, in percent of the overall speed.
    /// </summary>
    private const int MaxSpeedPercent = 300;

    /// <summary>
    /// Every kind of piece.
    /// </summary>
    private static readonly BeltKind[] Kinds = Enum.GetValues<BeltKind>();

    /// <summary>
    /// Raised when a value may have changed.
    /// </summary>
    public event Action Changed;

    /// <summary>
    /// Runs the belts and offers the pieces in the build menu. Turning it off drops the items on the belts to the
    /// ground and stops the belts. The pieces stay where they are.
    /// </summary>
    /// <value>
    /// True to run the belts. Defaults to <c>true</c>.
    /// </value>
    private readonly ConfigEntry<bool> _enabled;

    /// <summary>
    /// How fast items move on all pieces.
    /// </summary>
    /// <value>
    /// Percent of one cell per second, 25 to 500. Defaults to <c>100</c>.
    /// </value>
    private readonly ConfigEntry<int> _overallPercent;

    /// <summary>
    /// How fast items move on each kind of piece.
    /// </summary>
    /// <value>
    /// Percent of the overall speed, 25 to 300. Defaults to <c>100</c>.
    /// </value>
    private readonly Dictionary<BeltKind, ConfigEntry<int>> _speeds = new();

    /// <summary>
    /// How many coins each piece costs.
    /// </summary>
    /// <value>
    /// Coins, 10 to five times the default. Defaults to <see cref="BeltPrices.Default"/>.
    /// </value>
    private readonly Dictionary<BeltKind, ConfigEntry<int>> _coins = new();

    /// <summary>
    /// How many building materials each piece costs.
    /// </summary>
    /// <value>
    /// Percent of <see cref="BeltPrices.Default"/>, 0 to 300. Defaults to <c>100</c>.
    /// </value>
    private readonly Dictionary<BeltKind, ConfigEntry<int>> _materials = new();

    /// <summary>
    /// Makes teleporters cost what their materials are made of.
    /// </summary>
    /// <value>
    /// True for raw ingredients. Defaults to <c>false</c>.
    /// </value>
    private readonly ConfigEntry<bool> _rawIngredients;

    /// <summary>
    /// How much EGO each package costs, by <see cref="TechPackage.Key"/>.
    /// </summary>
    /// <value>
    /// Percent of <see cref="TechPackage.Cost"/>, 10 to 300. Defaults to <c>100</c>.
    /// </value>
    private readonly Dictionary<string, ConfigEntry<int>> _ego = new(StringComparer.Ordinal);

    /// <summary>
    /// The host's values while the player is a guest. They count instead of the player's own ones, and are empty
    /// otherwise.
    /// </summary>
    private Dictionary<ConfigEntryBase, int> _host = new();

    /// <summary>
    /// Reads the settings from the config file, and adds the ones it doesn't have yet.
    /// </summary>
    /// <param name="config">The mod's config file.</param>
    public ConveyorSettings(ConfigFile config)
    {
        _enabled = config.Bind(
            "General",
            "Enabled",
            true,
            "Runs the belts and offers the pieces in the build menu. Turning it off drops the items on the belts to the ground and stops the belts. The pieces stay where they are."
        );
        _overallPercent = BindInt(
            config,
            "General",
            "SpeedPercent",
            100,
            MinOverallPercent,
            MaxOverallPercent,
            "Speed on all pieces in percent. At 100 an item moves one cell per second."
        );
        _rawIngredients = config.Bind(
            "General",
            "RawIngredients",
            false,
            "Makes teleporters cost the raw ingredients of their materials instead, so they don't need an Advanced Materials Factory."
        );
        foreach (BeltKind kind in Kinds)
        {
            string piece = $"one {PieceText.Name(kind).ToLowerInvariant()}";
            Cost price = BeltPrices.Default(kind);
            _speeds[kind] = BindInt(
                config,
                "Speed",
                kind.ToString(),
                100,
                MinSpeedPercent,
                MaxSpeedPercent,
                "Speed on this piece in percent of SpeedPercent."
            );
            _coins[kind] = BindInt(
                config,
                "Coins",
                kind.ToString(),
                price.Coins,
                BeltPrices.MinCoins,
                BeltPrices.MaxCoins(kind),
                $"Coins for {piece}."
            );
            _materials[kind] = BindInt(
                config,
                "MaterialPercent",
                kind.ToString(),
                100,
                0,
                BeltPrices.MaxMaterialPercent,
                $"Building materials for {piece} in percent, which are delivered before the piece stands. 0 = none, it stands at once."
            );
        }

        foreach (TechPackage package in TechPlan.Packages)
        {
            _ego[package.Key] = BindInt(
                config,
                "Ego",
                package.Key,
                100,
                TechPlan.MinPercent,
                TechPlan.MaxPercent,
                $"EGO for the {package.Name} package in percent, and for more of its pieces. At 100 the package costs {package.Cost} EGO."
            );
        }

        config.SettingChanged += OnSettingChanged;
    }

    /// <summary>
    /// Returns the name of a setting in messages to guests.
    /// </summary>
    /// <param name="setting">The setting.</param>
    private static string NameOf(ConfigEntryBase setting)
    {
        return $"{setting.Definition.Section}.{setting.Definition.Key}";
    }

    /// <summary>
    /// Adds a whole number to the config file and returns its setting.
    /// </summary>
    /// <param name="config">The mod's config file.</param>
    /// <param name="section">The section of the file.</param>
    /// <param name="key">The setting's name in the file.</param>
    /// <param name="value">The default.</param>
    /// <param name="min">The lowest number allowed.</param>
    /// <param name="max">The highest number allowed.</param>
    /// <param name="description">The explanation in the file.</param>
    private static ConfigEntry<int> BindInt(
        ConfigFile config,
        string section,
        string key,
        int value,
        int min,
        int max,
        string description
    )
    {
        return config.Bind(
            section,
            key,
            value,
            new ConfigDescription(
                description,
                new AcceptableValueRange<int>(
                    min,
                    max
                )
            )
        );
    }

    /// <summary>
    /// Returns the ID of a slider in the Mod Menu.
    /// </summary>
    /// <param name="setting">The start of the ID, such as "speed".</param>
    /// <param name="kind">The kind of piece the slider is for.</param>
    private static string Key(
        string setting,
        BeltKind kind
    )
    {
        return $"{setting}_{kind.ToString().ToLowerInvariant()}";
    }

    /// <summary>
    /// True while the belts run.
    /// </summary>
    public bool IsEnabled => ValueOf(_enabled);

    /// <summary>
    /// Number of cells an item moves per second at normal speed.
    /// </summary>
    public float CellsPerSecond => Math.Clamp(
        ValueOf(_overallPercent),
        MinOverallPercent,
        MaxOverallPercent
    ) / 100f;

    /// <summary>
    /// Returns how many coins a piece costs.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    public int Coins(BeltKind kind)
    {
        return ValueOf(_coins[kind]);
    }

    /// <summary>
    /// Returns true when a piece costs what its materials are made of. Only teleporters can.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    public bool UsesRawIngredients(BeltKind kind)
    {
        return kind == BeltKind.Teleporter && ValueOf(_rawIngredients);
    }

    /// <summary>
    /// Returns how many building materials a piece costs, in percent of the usual ones.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    public int MaterialPercent(BeltKind kind)
    {
        return ValueOf(_materials[kind]);
    }

    /// <summary>
    /// Returns the speed of a kind of piece, as a factor of <see cref="CellsPerSecond"/>.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    public float Speed(BeltKind kind)
    {
        return Math.Clamp(
            ValueOf(_speeds[kind]),
            MinSpeedPercent,
            MaxSpeedPercent
        ) / 100f;
    }

    /// <summary>
    /// Returns the price of a package in percent of the usual one.
    /// </summary>
    /// <param name="package">The package.</param>
    public int EgoPercent(TechPackage package)
    {
        return Math.Clamp(
            ValueOf(_ego[package.Key]),
            TechPlan.MinPercent,
            TechPlan.MaxPercent
        );
    }

    /// <summary>
    /// Returns the player's own values by name, for guests.
    /// </summary>
    public Dictionary<string, int> Share()
    {
        Dictionary<string, int> values = Numbers.ToDictionary(
            NameOf,
            number => number.Value
        );
        foreach (ConfigEntry<bool> toggle in Toggles)
        {
            values[NameOf(toggle)] = toggle.Value ? 1 : 0;
        }

        return values;
    }

    /// <summary>
    /// Uses the values of the host instead of the player's own ones.
    /// </summary>
    /// <param name="values">What the host's <see cref="Share"/> has returned, or an empty list to stop.</param>
    public void Follow(IReadOnlyDictionary<string, int> values)
    {
        // Never change the old list, because the simulation may be reading it.
        _host = Numbers.Concat<ConfigEntryBase>(Toggles).Where(setting => values.ContainsKey(NameOf(setting))).ToDictionary(
            setting => setting,
            setting => values[NameOf(setting)]
        );
        Changed?.Invoke();
    }

    /// <summary>
    /// Adds a control for each setting to the Mod Menu, in sections.
    /// </summary>
    /// <param name="page">The mod's page.</param>
    public void AddTo(ModPage page)
    {
        page.AddToggle(
            "enabled",
            "CONVEYOR BELTS",
            _enabled
        )
            .AddSlider(
                "speed",
                "SPEED OF ALL PIECES IN %",
                _overallPercent,
                MinOverallPercent,
                MaxOverallPercent
            )
            .AddHeading("SPEED OF EACH PIECE IN %");
        foreach (BeltKind kind in Kinds)
        {
            page.AddSlider(
                Key(
                    "speed",
                    kind
                ),
                PieceText.Name(kind),
                _speeds[kind],
                MinSpeedPercent,
                MaxSpeedPercent
            );
        }

        page.AddHeading("COINS PER PIECE");
        foreach (BeltKind kind in Kinds)
        {
            page.AddSlider(
                Key(
                    "coins",
                    kind
                ),
                PieceText.Name(kind),
                _coins[kind],
                BeltPrices.MinCoins,
                BeltPrices.MaxCoins(kind)
            );
        }

        page.AddHeading("BUILDING MATERIALS PER PIECE IN %");
        foreach (BeltKind kind in Kinds)
        {
            page.AddSlider(
                Key(
                    "materials",
                    kind
                ),
                PieceText.Name(kind),
                _materials[kind],
                0,
                BeltPrices.MaxMaterialPercent
            );
        }

        page.AddToggle(
            "raw_ingredients",
            "RAW INGREDIENTS FOR TELEPORTERS",
            _rawIngredients
        )
            .AddHeading("EGO PER PACKAGE IN %");
        foreach (TechPackage package in TechPlan.Packages)
        {
            page.AddSlider(
                $"ego_{package.Key}",
                package.Name,
                _ego[package.Key],
                TechPlan.MinPercent,
                TechPlan.MaxPercent
            );
        }
    }

    /// <summary>
    /// The settings with a number.
    /// </summary>
    private IEnumerable<ConfigEntry<int>> Numbers => _speeds.Values
        .Concat(_coins.Values)
        .Concat(_materials.Values)
        .Concat(_ego.Values)
        .Append(_overallPercent);

    /// <summary>
    /// The settings that are on or off.
    /// </summary>
    private IEnumerable<ConfigEntry<bool>> Toggles => new[] { _enabled, _rawIngredients };

    /// <summary>
    /// Returns the number that counts in this town.
    /// </summary>
    /// <param name="number">The setting.</param>
    private int ValueOf(ConfigEntry<int> number)
    {
        return _host.TryGetValue(
            number,
            out int value
        ) ? (int)number.Description.AcceptableValues.Clamp(value) : number.Value;
    }

    /// <summary>
    /// Returns whether a setting is on in this town.
    /// </summary>
    /// <param name="toggle">The setting.</param>
    private bool ValueOf(ConfigEntry<bool> toggle)
    {
        return _host.TryGetValue(
            toggle,
            out int value
        ) ? value != 0 : toggle.Value;
    }

    /// <summary>
    /// Passes on that the player has changed a setting.
    /// </summary>
    /// <param name="sender">The config file.</param>
    /// <param name="args">The setting that changed.</param>
    private void OnSettingChanged(
        object sender,
        SettingChangedEventArgs args
    )
    {
        Changed?.Invoke();
    }
}
