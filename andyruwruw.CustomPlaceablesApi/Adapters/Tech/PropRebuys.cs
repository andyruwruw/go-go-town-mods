using System;
using System.Collections.Generic;
using System.Linq;
using Core.Common;
using Core.GameData;
using Core.GameData.Data;
using Core.Networking;
using Core.TechTree;
using GoGoTownMods.CustomPlaceables.BuildMenu;
using GoGoTownMods.CustomPlaceables.Core.Coop;
using GoGoTownMods.CustomPlaceables.Core.Saving;
using GoGoTownMods.CustomPlaceables.Core.Tech;
using GoGoTownMods.CustomPlaceables.Props;
using GoGoTownMods.SaveData;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace GoGoTownMods.CustomPlaceables.Tech;

/// <summary>
/// Sells more of mods' props for EGO, in the Tech app's Rebuy tab and in the build menu, and knows how many of each
/// prop the town may have.
///
/// The game saves the IDs of what was bought there, and without the mods it can't resolve them. So these purchases
/// never reach the game: <see cref="PlaceablesData.Rebuys"/> counts them instead.
///
/// In someone else's town, all numbers come from the host through <see cref="RebuySharing"/>.
/// </summary>
internal sealed class PropRebuys
{
    /// <summary>
    /// Every prop mods registered.
    /// </summary>
    private readonly IReadOnlyList<RegisteredProp> _props;

    /// <summary>
    /// The packages that gave the town the first ones.
    /// </summary>
    private readonly TechPackages _tech;

    /// <summary>
    /// The offers of mods.
    /// </summary>
    private readonly Dictionary<RegisteredProp, RebuyOffer> _offers = new();

    /// <summary>
    /// The offers as the game knows them, once they were in a town.
    /// </summary>
    private readonly Dictionary<RegisteredProp, TechTreeRebuySO.Entry> _entries = new();

    /// <summary>
    /// The props whose offers are in the running town's list.
    /// </summary>
    private readonly HashSet<RegisteredProp> _listed = new();

    /// <summary>
    /// The saved data of the running town, or null for a guest in someone else's.
    /// </summary>
    private PlaceablesData _data;

    /// <summary>
    /// Creates it without offers.
    /// </summary>
    /// <param name="props">Every prop mods registered.</param>
    /// <param name="tech">The packages that gave the town the first ones.</param>
    public PropRebuys(
        IReadOnlyList<RegisteredProp> props,
        TechPackages tech
    )
    {
        _props = props;
        _tech = tech;
    }

    /// <summary>
    /// The running town's list of what can be bought again.
    /// </summary>
    private static TechTreeRebuySO.Instance Town => GameDataManager.Instance?.TechTree?.m_techTreeRebuy;

    /// <summary>
    /// True only when the patches work that sell the props. Without them nobody could get more, so there is no limit.
    /// </summary>
    public bool Works { get; set; }

    /// <summary>
    /// The numbers the host has sent about its town, for a guest in it.
    /// </summary>
    public SupplyBoard FromHost { get; } = new();

    /// <summary>
    /// Offers more of a prop, or changes the offer.
    /// </summary>
    /// <param name="registration">What the mod got for its prop.</param>
    /// <param name="offer">The amount and the prices.</param>
    public void Offer(
        ModdedProp registration,
        RebuyOffer offer
    )
    {
        RegisteredProp prop = _props.FirstOrDefault(known => known.Registration == registration)
            ?? throw new ArgumentException("SetRebuy needs a prop from RegisterProp.");
        _offers[prop] = offer;
    }

    /// <summary>
    /// Returns how many of a prop can stand in the running town at once, or null when there is no limit.
    /// </summary>
    /// <param name="prop">The prop.</param>
    public int? LimitOf(RegisteredProp prop)
    {
        return SupplyOf(prop).Limit;
    }

    /// <summary>
    /// Returns the limits and prices in the running town by the key of the prop, for guests.
    /// </summary>
    public IEnumerable<KeyValuePair<string, PropSupply>> Supplies()
    {
        return _props.Select(prop => new KeyValuePair<string, PropSupply>(
            prop.Key,
            SupplyOf(prop)
        ));
    }

    /// <summary>
    /// Takes over what the town that just started has bought.
    /// </summary>
    /// <param name="data">The town's saved data, or null for a guest.</param>
    public void Start(PlaceablesData data)
    {
        _data = data;
        TakeOutOfTown();
    }

    /// <summary>
    /// Puts the offers into the running town's list, as soon as its props have a limit. Called every frame.
    /// </summary>
    public void Refresh()
    {
        if (!Works)
        {
            return;
        }

        foreach (KeyValuePair<RegisteredProp, TechTreeRebuySO.Entry> listed in _entries.Where(entry => _listed.Contains(entry.Key)))
        {
            listed.Value.m_amountToUnlock = SupplyOf(listed.Key).Amount;
        }

        List<RegisteredProp> missing = _props
            .Where(prop => !_listed.Contains(prop) && prop.Registration.CanBePlaced && SupplyOf(prop).Amount > 0)
            .ToList();
        if (missing.Count == 0)
        {
            return;
        }

        try
        {
            AddToTown(missing);
        }
        catch (Exception ex)
        {
            Works = false;
            Plugin.Logger.LogError($"More of mods' props can't be bought in this version of the game, so there is no limit on them. {ex}");
        }
    }

    /// <summary>
    /// Finds the current price of one of our offers, or returns false for the game's own.
    /// </summary>
    /// <param name="entry">Any offer.</param>
    /// <param name="price">The price in EGO.</param>
    public bool TryGetPrice(
        TechTreeRebuySO.Entry entry,
        out int price
    )
    {
        RegisteredProp prop = Find(entry);
        price = prop == null ? 0 : SupplyOf(prop).Price;
        return prop != null;
    }

    /// <summary>
    /// Pays for more of a prop in one's own town and remembers it. Returns false when the player may not or can't.
    /// </summary>
    /// <param name="playerId">The actor ID of the player who buys it.</param>
    /// <param name="key">The key of the prop.</param>
    public bool TryPay(
        int playerId,
        string key
    )
    {
        RegisteredProp prop = _data == null ? null : _listed.FirstOrDefault(listed => listed.Key == key);
        PropSupply supply = prop == null ? PropSupply.Unlimited : SupplyOf(prop);
        if (supply.Amount == 0
            || !PlayerPermissionSO.HasPermission(
                playerId,
                PlayerPermissionSO.EMPPermission.Purchase_EGO
            )
            || !GameData_EGO.CanAfford(supply.Price))
        {
            return false;
        }

        GameData_EGO.SpendEGO(supply.Price);
        _data.Rebuys[key] = supply.Purchases + 1;
        Plugin.Logger.LogInfo($"Bought {supply.Amount} more of {key} for {supply.Price} EGO. The town can now have {LimitOf(prop)}.");
        return true;
    }

    /// <summary>
    /// Tells the game's open menus that more of a prop was bought, so they show the new number and price.
    /// </summary>
    /// <param name="key">The key of the prop.</param>
    public void Announce(string key)
    {
        RegisteredProp prop = _listed.FirstOrDefault(listed => listed.Key == key);
        if (prop != null)
        {
            Town?.OnEntryUnlocked?.Invoke(_entries[prop]);
        }
    }

    /// <summary>
    /// True for an offer of a mod.
    /// </summary>
    /// <param name="entry">Any offer.</param>
    public bool IsOurs(TechTreeRebuySO.Entry entry)
    {
        return Find(entry) != null;
    }

    /// <summary>
    /// Returns the key of the prop of one of our offers.
    /// </summary>
    /// <param name="entry">One of our offers.</param>
    public string KeyOf(TechTreeRebuySO.Entry entry)
    {
        return Find(entry).Key;
    }

    /// <summary>
    /// Finds the prop of one of our offers, or returns null for the game's own.
    /// </summary>
    /// <param name="entry">Any offer; may be null.</param>
    private RegisteredProp Find(TechTreeRebuySO.Entry entry)
    {
        return entry == null ? null : _entries.FirstOrDefault(known => known.Value.Pointer == entry.Pointer).Key;
    }

    /// <summary>
    /// Returns how many of a prop the running town may have, and what more of them cost.
    /// </summary>
    /// <param name="prop">The prop.</param>
    private PropSupply SupplyOf(RegisteredProp prop)
    {
        if (_data == null)
        {
            return FromHost.Of(prop.Key);
        }

        RebuyOffer offer = _offers.GetValueOrDefault(prop);
        return offer != null && !Works ? PropSupply.Unlimited : PropSupply.Of(
            _tech.QuantitiesOf(prop),
            offer,
            _data.Rebuys.GetValueOrDefault(prop.Key)
        );
    }

    /// <summary>
    /// Puts offers into the running town's list.
    /// </summary>
    /// <param name="props">The props whose offers are missing.</param>
    private void AddToTown(List<RegisteredProp> props)
    {
        TechTreeRebuySO.Instance town = Town;
        Il2CppReferenceArray<TechTreeRebuySO.Entry> entries = town?.Source?.m_entries;
        TechTreeRebuySO.Entry example = entries?.FirstOrDefault(entry => entry != null)
            ?? throw new InvalidOperationException("The game sells nothing again.");
        foreach (RegisteredProp prop in props)
        {
            if (!_entries.TryGetValue(
                prop,
                out TechTreeRebuySO.Entry entry
            ))
            {
                entry = Create(
                    prop,
                    example
                );
                _entries[prop] = entry;
            }

            entry.m_amountToUnlock = SupplyOf(prop).Amount;
            town.m_actorToEntry[prop.Type] = entry;
            _listed.Add(prop);
        }

        town.Source.m_entries = new Il2CppReferenceArray<TechTreeRebuySO.Entry>(
            entries.Concat(props.Select(prop => _entries[prop])).ToArray()
        );
        Plugin.Logger.LogInfo($"More of these can be bought with EGO: {string.Join(", ", props.Select(prop => prop.Key))}.");
    }

    /// <summary>
    /// Takes our offers out of the game's list, which can still have them from the last town.
    /// </summary>
    private void TakeOutOfTown()
    {
        _listed.Clear();
        TechTreeRebuySO.Instance town = _entries.Count == 0 ? null : Town;
        if (town?.Source?.m_entries == null)
        {
            return;
        }

        town.Source.m_entries = new Il2CppReferenceArray<TechTreeRebuySO.Entry>(
            town.Source.m_entries.Where(entry => !IsOurs(entry)).ToArray()
        );
        foreach (RegisteredProp prop in _entries.Keys)
        {
            town.m_actorToEntry?.Remove(prop.Type);
        }
    }

    /// <summary>
    /// Makes an offer the game's menus can show. Its prices are never read, because patches answer for them.
    /// </summary>
    /// <param name="prop">The prop.</param>
    /// <param name="example">One of the game's own, whose references to prices are valid.</param>
    private TechTreeRebuySO.Entry Create(
        RegisteredProp prop,
        TechTreeRebuySO.Entry example
    )
    {
        return new TechTreeRebuySO.Entry
        {
            m_id = MenuTexts.Id($"rebuy/{prop.Key}"),
            m_item = prop.Type,
            m_maxPurchaseCount = -1,
            m_requiresAdditionalDiscoveries = new Il2CppReferenceArray<ScriptableObjectWithGUID>(0),
            m_cost = example.m_cost,
            m_increasedCostPerPurchase = example.m_increasedCostPerPurchase,
            m_maxCost = example.m_maxCost,
        };
    }
}
