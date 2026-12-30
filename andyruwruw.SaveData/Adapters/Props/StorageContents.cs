using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Items;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace GoGoTownMods.SaveData.Props;

/// <summary>
/// Reads and fills the storage of an actor.
///
/// Every item in a storage is an actor of its own, and the storage only lists their IDs.
/// </summary>
internal static class StorageContents
{
    /// <summary>
    /// Returns the actor IDs of the items in a storage, or none when the actor has no storage.
    /// </summary>
    /// <param name="actorId">The actor's ID.</param>
    public static List<int> IdsIn(int actorId)
    {
        var ids = new List<int>();
        Il2CppSystem.Collections.Generic.List<ItemStorage<ItemActorType>.Item> items = StorageModule.Components.Has(actorId)
            ? StorageModule.Components.Get(actorId)?.StoredItems?.m_items
            : null;
        for (int i = 0; i < (items?.Count ?? 0); i++)
        {
            ids.Add(items[i].Value);
        }

        return ids;
    }

    /// <summary>
    /// Runs something while a storage lists no items, so their IDs don't end up in its stored state.
    /// </summary>
    /// <param name="component">A component of an actor. Any other than a storage is left alone.</param>
    /// <param name="write">Turns the component into bytes.</param>
    public static byte[] WithoutItems(
        Il2CppSystem.Object component,
        Func<byte[]> write
    )
    {
        ActorItemStorage storage = component.TryCast<StorageModule.Component>()?.StoredItems;
        if (storage == null)
        {
            return write();
        }

        Il2CppSystem.Collections.Generic.List<ItemStorage<ItemActorType>.Item> items = storage.m_items;
        storage.m_items = new Il2CppSystem.Collections.Generic.List<ItemStorage<ItemActorType>.Item>();
        try
        {
            return write();
        }
        finally
        {
            storage.m_items = items;
        }
    }

    /// <summary>
    /// Puts items into a storage, even more than fit, because the game allows that in its own saves too.
    ///
    /// Unlike the game's own method for adding an item, this doesn't count them as newly collected.
    /// </summary>
    /// <param name="storageId">The actor ID of the storage.</param>
    /// <param name="items">The items, already created.</param>
    public static void Put(
        int storageId,
        IEnumerable<Actor> items
    )
    {
        StorageModule.Component component = StorageModule.Components.Get(storageId);
        ActorItemStorage storage = component.StoredItems;
        int most = storage.m_maxQuantity;
        storage.m_maxQuantity = 0;
        storage._Area_k__BackingField = int.MaxValue;
        storage.RecalculateAvailableStorage();
        try
        {
            foreach (Actor item in items)
            {
                if (storage.TryAdd(
                    SizeOf(item.ActorType),
                    item.Id
                ))
                {
                    Actor.AddChild(
                        storageId,
                        item.Id
                    );
                }
            }
        }
        finally
        {
            storage.m_maxQuantity = most;
            storage.RefreshArea();
        }

        component.Commit(true);
    }

    /// <summary>
    /// Returns the size of an item, or a single unit when its type has none.
    /// </summary>
    /// <param name="type">The item's type.</param>
    private static Vector3Int SizeOf(ActorType type)
    {
        Il2CppReferenceArray<ActorModule> modules = type.Modules;
        for (int i = 0; i < (modules?.Length ?? 0); i++)
        {
            ItemSize size = modules[i]?.TryCast<ItemSizeModule>()?.m_itemSize;
            if (size != null)
            {
                return size.m_itemSize;
            }
        }

        return new Vector3Int(
            1,
            1,
            1
        );
    }
}
