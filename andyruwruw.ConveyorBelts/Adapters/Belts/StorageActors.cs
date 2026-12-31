using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Player;
using Core.Visuals;
using Core.Visuals.Types;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Tells which storages belong to buildings, and moves single items into storages and out of them.
///
/// Call it only from the main thread, after <c>SimManager.WaitForSimWindow</c>.
/// </summary>
public static class StorageActors
{
    /// <summary>
    /// Returns true for people, vehicles, and loose items, which can have a storage but are no buildings.
    /// </summary>
    /// <param name="actorId">The actor's ID.</param>
    public static bool IsCarrier(int actorId)
    {
        ActorType type = actorId > 0 ? ActorManager.Instance?.GetActorType(actorId) : null;
        return PlayerManager.IsPlayer(actorId)
            || type?.TryCast<ItemActorType>() != null
            || type?.TryCast<AgentActorType>() != null
            || type?.TryCast<VehicleActorType>() != null;
    }

    /// <summary>
    /// Returns true when the storages of an actor belong to a building. People, vehicles, loose items, and zones are
    /// left out.
    /// </summary>
    /// <param name="actorId">The actor's ID.</param>
    public static bool CanOwnStorage(int actorId)
    {
        return ActorManager.Instance?.GetActorType(actorId) != null
            && !IsCarrier(actorId)
            && !ZoneModule.Components.Has(actorId);
    }

    /// <summary>
    /// Puts a new item into a storage, or returns false when the storage takes no more. The game shows how it hops from
    /// a point to its place.
    /// </summary>
    /// <param name="storageId">The actor ID of the storage, or of a player for their backpack.</param>
    /// <param name="type">The item type.</param>
    /// <param name="from">Where the middle of the item is now, in the grid's own coordinates.</param>
    public static bool TryGive(
        int storageId,
        ItemActorType type,
        Vector3 from
    )
    {
        ActorManager actors = ActorManager.Instance;
        int positioned = PositionModule.Components.Has(storageId) ? storageId : Actor.GetParentActor(storageId);
        if (actors == null
            || !PositionModule.Components.Has(positioned)
            || !StorageModule.Component.CanAdd(
                storageId,
                type,
                out StorageModule.Component.EAddStatus _
            ))
        {
            return false;
        }

        Actor item = actors.CreateActorWithPosition(
            type,
            PositionModule.Components.Get(positioned).Position
        );
        if (item == null)
        {
            return false;
        }

        // Before Add, like the game does it. The storage only knows the item's place a frame later, and until then the
        // item would show up in the corner.
        FluxOp_ItemLaunch.From(
            item.Id,
            from,
            Quaternion.identity,
            0f
        );
        if (StorageModule.Component.Add(
            storageId,
            item.Id
        ))
        {
            return true;
        }

        actors.DestroyActor(
            item.Id,
            true
        );
        return false;
    }

    /// <summary>
    /// Takes one item out of a storage and destroys its actor, or returns false when there is none.
    /// </summary>
    /// <param name="storage">The storage.</param>
    /// <param name="type">The item type.</param>
    /// <param name="place">Where the middle of the item was in Unity's world, or null when it had no model.</param>
    public static bool TryTake(
        StorageModule.Component storage,
        ItemActorType type,
        out Vector3? place
    )
    {
        place = null;
        Actor item = type == null ? null : storage.Take(type);
        if (item == null)
        {
            return false;
        }

        if (ActorVisuals.TryGetVisual(
            item.Id,
            out ActorVisual visual
        ) && visual != null)
        {
            place = visual.transform.position;
        }

        storage.Commit(true);
        ActorManager.Instance.DestroyActor(
            item.Id,
            true
        );
        return true;
    }
}
