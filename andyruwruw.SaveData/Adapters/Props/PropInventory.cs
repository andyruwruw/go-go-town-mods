using System;
using System.Collections.Generic;
using Core.Actors.Types;
using Core.GameData;
using Core.GameData.Data;

namespace GoGoTownMods.SaveData.Props;

/// <summary>
/// The list of props players can choose in the build menu.
///
/// It is part of the game's save, and changes to it through the game's own methods are sent to guests. So entries for
/// props of mods are made here without telling anyone, and are taken out of every save and of the list a guest gets.
/// </summary>
internal static class PropInventory
{
    /// <summary>
    /// The limit of a type players can place as often as they like. The game uses the same number for it.
    /// </summary>
    public const int Unlimited = -1;

    /// <summary>
    /// Finds the running town's list, or returns null when there is no town.
    /// </summary>
    public static GameData_Inventory_Props Find()
    {
        Il2CppSystem.Collections.Generic.List<GameData> all = GameDataManager.Instance?.m_gameData;
        for (int i = 0; all != null && i < all.Count; i++)
        {
            GameData_Inventory_Props inventory = all[i]?.TryCast<GameData_Inventory_Props>();
            if (inventory != null)
            {
                return inventory;
            }
        }

        return null;
    }

    /// <summary>
    /// Whether players can choose a type.
    /// </summary>
    /// <param name="inventory">The town's list.</param>
    /// <param name="type">The type.</param>
    public static bool Has(
        GameData_Inventory_Props inventory,
        PropActorType type
    )
    {
        return UidLookup.Get(
            inventory.m_entries,
            type.GUID
        ) != null;
    }

    /// <summary>
    /// Lets players choose a type.
    /// </summary>
    /// <param name="inventory">The town's list.</param>
    /// <param name="type">The type.</param>
    /// <param name="limit">How many can stand in the town at once, or <see cref="Unlimited"/>.</param>
    public static void Add(
        GameData_Inventory_Props inventory,
        PropActorType type,
        int limit
    )
    {
        var entry = new GameData_Inventory<PropActorType>.Entry
        {
            ID = type.GUID,
            NonSerializedCapacity = limit,
        };
        UidLookup.SetStruct(
            inventory.m_entries,
            type.GUID,
            entry
        );
    }

    /// <summary>
    /// Takes a type away from the build menu. Placed ones stay.
    /// </summary>
    /// <param name="inventory">The town's list.</param>
    /// <param name="type">The type.</param>
    public static void Remove(
        GameData_Inventory_Props inventory,
        PropActorType type
    )
    {
        UidLookup.Remove(
            inventory.m_entries,
            type.GUID
        );
    }

    /// <summary>
    /// Takes types out of the list for a moment, and returns a function that puts them back.
    /// </summary>
    /// <param name="types">The types.</param>
    public static Action TakeOut(IEnumerable<ModdedProp> types)
    {
        GameData_Inventory_Props inventory = Find();
        var entries = new List<(PropActorType Type, Il2CppSystem.Object Entry)>();
        foreach (ModdedProp modded in types)
        {
            Il2CppSystem.Object entry = inventory == null ? null : UidLookup.Get(
                inventory.m_entries,
                modded.Type.GUID
            );
            if (entry != null)
            {
                entries.Add((modded.Type, entry));
            }
        }

        entries.ForEach(taken => Remove(
            inventory,
            taken.Type
        ));
        return () => entries.ForEach(taken => UidLookup.SetStruct(
            inventory.m_entries,
            taken.Type.GUID,
            taken.Entry
        ));
    }
}
