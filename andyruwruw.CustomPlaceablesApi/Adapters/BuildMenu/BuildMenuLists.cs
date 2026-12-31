using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors.Types;
using Core.Categories;
using Core.Common;
using Core.Sim;
using Core.UI.Inventory;
using GoGoTownMods.CustomPlaceables.Props;
using GoGoTownMods.CustomPlaceables.Tech;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace GoGoTownMods.CustomPlaceables.BuildMenu;

/// <summary>
/// Keeps the lists behind the game's build menu up to date: which menus there are, the order of the props, and which
/// props players can choose.
/// </summary>
internal sealed class BuildMenuLists
{
    /// <summary>
    /// Every prop mods registered.
    /// </summary>
    private readonly IReadOnlyList<RegisteredProp> _props;

    /// <summary>
    /// The menus of mods.
    /// </summary>
    private readonly CategoryBook _categories;

    /// <summary>
    /// Whether the player wants the MODDED OBJECTS tab.
    /// </summary>
    private readonly Func<bool> _isTabTurnedOn;

    /// <summary>
    /// The packages that unlock props.
    /// </summary>
    private readonly TechPackages _tech;

    /// <summary>
    /// Knows how many of each prop the town may have.
    /// </summary>
    private readonly PropRebuys _rebuys;

    /// <summary>
    /// Whether players can choose each prop, and how many the town may have or null for no limit, by key. Empty when a
    /// town starts, because a new sandbox town unlocks every prop, also ones that are turned off.
    /// </summary>
    private readonly Dictionary<string, (bool IsOffered, int? Limit)> _offered = new(StringComparer.Ordinal);

    /// <summary>
    /// Starts with the props registered so far and later.
    /// </summary>
    /// <param name="props">Every prop mods registered.</param>
    /// <param name="categories">The menus of mods.</param>
    /// <param name="tech">The packages that unlock props.</param>
    /// <param name="rebuys">Knows how many of each prop the town may have.</param>
    /// <param name="isTabTurnedOn">Whether the player wants the MODDED OBJECTS tab.</param>
    public BuildMenuLists(
        IReadOnlyList<RegisteredProp> props,
        CategoryBook categories,
        TechPackages tech,
        PropRebuys rebuys,
        Func<bool> isTabTurnedOn
    )
    {
        _props = props;
        _categories = categories;
        _tech = tech;
        _rebuys = rebuys;
        _isTabTurnedOn = isTabTurnedOn;
    }

    /// <summary>
    /// Returns a list with more entries at the end, or the same one when it has them all.
    /// </summary>
    /// <typeparam name="T">What is in the list.</typeparam>
    /// <param name="list">The game's list.</param>
    /// <param name="added">The entries it should have.</param>
    private static Il2CppArrayBase<T> With<T>(
        Il2CppArrayBase<T> list,
        IEnumerable<T> added
    )
        where T : ScriptableObjectWithGUID
    {
        var known = new HashSet<IntPtr>(list.Where(entry => entry != null).Select(entry => entry.Pointer));
        List<T> missing = added.Where(entry => !known.Contains(entry.Pointer)).ToList();
        return missing.Count == 0 ? list : new Il2CppReferenceArray<T>(list.Concat(missing).ToArray());
    }

    /// <summary>
    /// Whether a menu may show a prop. The game itself shows every prop in every menu for props, because it only has
    /// one.
    /// </summary>
    /// <param name="menu">Any menu.</param>
    /// <param name="type">Any prop.</param>
    public bool Shows(
        InventoryCategorySO menu,
        PropActorType type
    )
    {
        RegisteredProp prop = _props.FirstOrDefault(registered => registered.Type?.Pointer == type.Pointer);
        if (prop == null)
        {
            return !_categories.IsAdded(menu);
        }

        if (!prop.IsOffered)
        {
            return false;
        }

        return _categories.IsAdded(menu)
            ? IsModdedObjects(menu) || type.m_inventoryCategory?.Pointer == menu.Pointer
            : !_categories.IsAdded(type.m_inventoryCategory);
    }

    /// <summary>
    /// Whether a menu has something to show. Always true for the game's own.
    /// </summary>
    /// <param name="menu">Any menu.</param>
    public bool HasItems(InventoryCategorySO menu)
    {
        if (IsModdedObjects(menu))
        {
            return _isTabTurnedOn() && _props.Any(prop => prop.IsOffered);
        }

        return !_categories.IsAdded(menu)
            || _props.Any(prop => prop.IsOffered && prop.Type.m_inventoryCategory?.Pointer == menu.Pointer);
    }

    /// <summary>
    /// Adds the menus and props of mods to the lists the build menu is made from, right before it is made.
    /// </summary>
    /// <param name="inventory">The build menu.</param>
    public void AddTo(UIV_Inventory inventory)
    {
        if (inventory.CategoryOrder?.m_collection != null)
        {
            inventory.CategoryOrder.m_collection = With(
                inventory.CategoryOrder.m_collection,
                _categories.Added
            );
        }

        if (inventory.PropSortOrder?.m_collection != null)
        {
            inventory.PropSortOrder.m_collection = With(
                inventory.PropSortOrder.m_collection,
                _props.Select(prop => prop.Type).Where(type => type != null)
            );
        }
    }

    /// <summary>
    /// Forgets the last town.
    /// </summary>
    public void Start()
    {
        _offered.Clear();
    }

    /// <summary>
    /// Lets players choose the props that are unlocked, as many as the town may have, and no others.
    /// </summary>
    public void Refresh()
    {
        foreach (RegisteredProp prop in _props)
        {
            prop.Refresh(_tech.IsUnlocked(prop));
            (bool IsOffered, int? Limit) now = (prop.IsOffered, prop.IsOffered ? _rebuys.LimitOf(prop) : null);
            if (prop.Type == null || (_offered.TryGetValue(
                prop.Key,
                out (bool IsOffered, int? Limit) before
            ) && before == now))
            {
                continue;
            }

            SimManager.WaitForSimWindow();
            if (now.Limit is int limit)
            {
                prop.Registration.UnlockUpTo(limit);
            }
            else
            {
                prop.Registration.IsUnlocked = now.IsOffered;
            }

            _offered[prop.Key] = now;
        }
    }

    /// <summary>
    /// Whether a menu is the MODDED OBJECTS tab.
    /// </summary>
    /// <param name="menu">Any menu.</param>
    private bool IsModdedObjects(InventoryCategorySO menu)
    {
        return _categories.ModdedObjects?.Pointer == menu.Pointer;
    }
}
