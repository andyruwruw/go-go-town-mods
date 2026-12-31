using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Items;
using GoGoTownMods.ConveyorBelts.Core;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Finds the game's item types by asset name.
/// </summary>
public sealed class ItemCatalog
{
    /// <summary>
    /// The lowest an item can be in a stack, in Unity units.
    /// </summary>
    private const float MinHeight = 0.08f;

    /// <summary>
    /// The tallest an item can be in a stack, in Unity units.
    /// </summary>
    private const float MaxHeight = 0.6f;

    /// <summary>
    /// Known item types by asset name.
    /// </summary>
    private readonly Dictionary<string, ItemActorType> _byName = new(StringComparer.Ordinal);

    /// <summary>
    /// True once <see cref="_byName"/> contains all of the game's items.
    /// </summary>
    private bool _isComplete;

    /// <summary>
    /// Returns the height of one item in a stack, by the size the game uses to fill storages.
    /// </summary>
    /// <param name="type">The item type.</param>
    public static float HeightOf(ItemActorType type)
    {
        Il2CppReferenceArray<ActorModule> modules = type?.Modules;
        if (modules != null)
        {
            foreach (ActorModule module in modules)
            {
                ItemSize size = module?.TryCast<ItemSizeModule>()?.m_itemSize;
                if (size != null)
                {
                    return Mathf.Clamp(
                        size.GetWorldSize().y,
                        MinHeight,
                        MaxHeight
                    );
                }
            }
        }

        return MinHeight;
    }

    /// <summary>
    /// Returns the item type with this asset name, or null when there is none.
    /// </summary>
    /// <param name="name">The item's asset name.</param>
    public ItemActorType Find(string name)
    {
        Complete();
        return name != null && _byName.TryGetValue(
            name,
            out ItemActorType type
        ) ? type : null;
    }

    /// <summary>
    /// Returns all item types of the game.
    /// </summary>
    public IEnumerable<ItemActorType> All()
    {
        Complete();
        return _byName.Values;
    }

    /// <summary>
    /// Returns the asset name of an item type, and remembers the type for <see cref="Find"/>.
    /// </summary>
    /// <param name="type">The item type.</param>
    public string NameOf(ItemActorType type)
    {
        string name = type.name;
        _byName[name] = type;
        return name;
    }

    /// <summary>
    /// Returns the item's name as the game shows it, in uppercase.
    /// </summary>
    /// <param name="name">The item's asset name.</param>
    public string Label(string name)
    {
        string label = Find(name)?.m_displayName?.GetTranslation();
        return (string.IsNullOrEmpty(label) ? name : label).ToUpperInvariant();
    }

    /// <summary>
    /// Forgets all item types. Call it when the town ends, because they are only valid until then.
    /// </summary>
    public void Clear()
    {
        _byName.Clear();
        _isComplete = false;
    }

    /// <summary>
    /// Drops an item to the ground, or returns false when the game refuses.
    /// </summary>
    /// <param name="cell">The cell to drop it in.</param>
    /// <param name="name">The item's asset name.</param>
    public bool TryDropAt(
        Cell cell,
        string name
    )
    {
        ItemActorType type = Find(name);
        ActorManager actors = ActorManager.Instance;
        return type != null
            && actors != null
            && TownGrid.TryGetPosition(
                cell,
                out PositionModule.Component.LevelPosition position
            )
            && actors.CreateActorWithPosition(
                type,
                position,
                a_sampleY: true
            ) != null;
    }

    /// <summary>
    /// Looks up all of the game's items, unless they are already known.
    /// </summary>
    private void Complete()
    {
        if (_isComplete)
        {
            return;
        }

        _isComplete = true;
        foreach (UnityEngine.Object asset in Resources.FindObjectsOfTypeAll(Il2CppType.Of<ItemActorType>()))
        {
            ItemActorType item = asset?.TryCast<ItemActorType>();
            if (item != null)
            {
                _byName.TryAdd(
                    item.name,
                    item
                );
            }
        }
    }
}
