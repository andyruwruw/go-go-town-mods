using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors.Categories;
using Core.Categories;
using Core.Common;
using Core.UI.Inventory.Modes;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GoGoTownMods.CustomPlaceables.BuildMenu;

/// <summary>
/// Finds the menus and groups of the game's build menu, and adds those of mods to the same lists.
/// </summary>
internal sealed class CategoryBook
{
    /// <summary>
    /// The key of the menu for props without one of their own.
    /// </summary>
    private const string ModdedKey = "modded-objects";

    /// <summary>
    /// The game's menus for props, by name.
    /// </summary>
    private readonly Dictionary<string, InventoryCategorySO> _vanilla = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The menus of mods, by key.
    /// </summary>
    private readonly Dictionary<string, InventoryCategorySO> _menus = new(StringComparer.Ordinal);

    /// <summary>
    /// The groups of mods, by key.
    /// </summary>
    private readonly Dictionary<string, UIDCollectionBase<ActorCategoryCollection_Props.Data>.Ref> _groups = new(StringComparer.Ordinal);

    /// <summary>
    /// Makes names the game's menus can show.
    /// </summary>
    private readonly MenuTexts _texts;

    /// <summary>
    /// The game's list of groups.
    /// </summary>
    private ActorCategoryCollection_Props _collection;

    /// <summary>
    /// Starts without menus.
    /// </summary>
    /// <param name="texts">Makes names the game's menus can show.</param>
    public CategoryBook(MenuTexts texts)
    {
        _texts = texts;
    }

    /// <summary>
    /// The MODDED OBJECTS tab.
    /// </summary>
    public InventoryCategorySO ModdedObjects { get; private set; }

    /// <summary>
    /// The menus of mods, with <see cref="ModdedObjects"/> last.
    /// </summary>
    public IEnumerable<InventoryCategorySO> Added => _menus.Values.OrderBy(menu => menu == ModdedObjects);

    /// <summary>
    /// Whether a menu is one of ours.
    /// </summary>
    /// <param name="menu">Any menu, or null.</param>
    public bool IsAdded(InventoryCategorySO menu)
    {
        return menu != null && _menus.Values.Any(added => added.Pointer == menu.Pointer);
    }

    /// <summary>
    /// Finds the game's menus and groups, and lists their names in the log.
    /// </summary>
    public void Read()
    {
        string mode = Il2CppType.Of<InventoryMode_Generic_Props>().FullName;
        IEnumerable<InventoryCategorySO> menus = Resources.FindObjectsOfTypeAll(Il2CppType.Of<InventoryCategorySO>()).Select(asset => asset.Cast<InventoryCategorySO>());
        foreach (InventoryCategorySO menu in menus.Where(menu => menu.InventoryMode?.Type?.FullName == mode))
        {
            _vanilla[menu.name] = menu;
        }

        _collection = Resources.FindObjectsOfTypeAll(Il2CppType.Of<ActorCategoryCollection_Props>()).FirstOrDefault()?.Cast<ActorCategoryCollection_Props>();
        ModdedObjects = CreateMenu(ModdedKey);
        ModdedObjects.Title = _texts.Get("MODDED OBJECTS");
        ModdedObjects.Description = _texts.Get("Everything your mods add to the build menu.");
        ModdedObjects.Icon = Copied.Icon;
        Plugin.Logger.LogInfo($"Menus for FindInventoryCategory: {string.Join(", ", _vanilla.Values.Select(menu => $"{menu.name} ({menu.Title?.GetTranslation()})"))}");
        Plugin.Logger.LogInfo($"Groups for FindPropCategory: {string.Join(", ", GroupNames())}");
    }

    /// <summary>
    /// Finds one of the game's menus, or returns the MODDED OBJECTS tab when there is none of that name.
    /// </summary>
    /// <param name="name">The name of its asset.</param>
    public InventoryCategorySO FindMenu(string name)
    {
        if (_vanilla.TryGetValue(
            name,
            out InventoryCategorySO menu
        ))
        {
            return menu;
        }

        Plugin.Logger.LogWarning($"The game has no menu '{name}'. What mods put there is in the MODDED OBJECTS tab instead, which players can turn on in the settings.");
        return ModdedObjects;
    }

    /// <summary>
    /// Finds one of the game's groups, or returns an empty reference when there is none of that name.
    /// </summary>
    /// <param name="name">The group's name.</param>
    public UIDCollectionBase<ActorCategoryCollection_Props.Data>.Ref FindGroup(string name)
    {
        for (int i = 0; _collection != null && i < _collection.m_values.Count; i++)
        {
            ActorCategoryCollection_Props.Data group = _collection.m_values[i];
            if (string.Equals(
                group.m_debugName,
                name,
                StringComparison.OrdinalIgnoreCase
            ))
            {
                return new UIDCollectionBase<ActorCategoryCollection_Props.Data>.Ref(
                    _collection.GUID,
                    group.m_uid,
                    group.m_debugName
                );
            }
        }

        Plugin.Logger.LogWarning($"The game has no group '{name}' in its build menu, so what mods put there is directly in the menu.");
        return new UIDCollectionBase<ActorCategoryCollection_Props.Data>.Ref();
    }

    /// <summary>
    /// Makes a menu as a copy of one of the game's, or returns the one that is there.
    /// </summary>
    /// <param name="key">The menu's key.</param>
    public InventoryCategorySO CreateMenu(string key)
    {
        if (!_menus.TryGetValue(
            key,
            out InventoryCategorySO menu
        ))
        {
            menu = UnityEngine.Object.Instantiate(Copied);
            menu.name = key;
            menu.hideFlags = HideFlags.DontUnloadUnusedAsset;
            menu.GUID = MenuTexts.Id($"menu/{key}");
            menu.m_hashCached = false;
            menu.Title = _texts.Get(key);
            menu.Description = _texts.Get(string.Empty);
            menu.Icon = null;
            _menus[key] = menu;
        }

        return menu;
    }

    /// <summary>
    /// Adds a group to the game's list, or returns the one that is there.
    /// </summary>
    /// <param name="key">The group's key.</param>
    /// <param name="group">The group.</param>
    public UIDCollectionBase<ActorCategoryCollection_Props.Data>.Ref AddGroup(
        string key,
        ActorCategoryCollection_Props.Data group
    )
    {
        if (_collection == null)
        {
            return new UIDCollectionBase<ActorCategoryCollection_Props.Data>.Ref();
        }

        if (!_groups.TryGetValue(
            key,
            out UIDCollectionBase<ActorCategoryCollection_Props.Data>.Ref added
        ))
        {
            group.m_uid = MenuTexts.Id($"group/{key}");
            group.m_debugName = key;
            group.DisplayTag = group.DisplayTag.IsEmpty ? group.DisplayName : group.DisplayTag;
            group.CustomIcon ??= new AssetReferenceSprite(string.Empty);
            _collection.m_values.Add(group);
            added = new UIDCollectionBase<ActorCategoryCollection_Props.Data>.Ref(
                _collection.GUID,
                group.m_uid,
                key
            );
            _groups[key] = added;
        }

        return added;
    }

    /// <summary>
    /// The game's menu that new ones are copied from.
    /// </summary>
    private InventoryCategorySO Copied => _vanilla.Values.OrderBy(
        menu => menu.name,
        StringComparer.Ordinal
    ).FirstOrDefault() ?? throw new InvalidOperationException("The game's build menu has no menu for props.");

    /// <summary>
    /// Lists the names of the game's groups.
    /// </summary>
    private IEnumerable<string> GroupNames()
    {
        for (int i = 0; _collection != null && i < _collection.m_values.Count; i++)
        {
            yield return _collection.m_values[i].m_debugName;
        }
    }
}
