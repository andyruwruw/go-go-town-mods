using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.Couriers;
using GoGoTownMods.ConveyorBelts.Core;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Takes items out of the buildings next to the belts, and puts items into them. An item on a belt has no actor: taking
/// one destroys its actor, and a building gets a new one.
///
/// Call it only from the main thread, after <c>SimManager.WaitForSimWindow</c>. Read components with <c>Has</c> and
/// <c>Get</c>, because <c>TryGet</c> crashes the game.
/// </summary>
public sealed class MachineAccess : IMachines
{
    /// <summary>
    /// The game's item types.
    /// </summary>
    private readonly ItemCatalog _items;

    /// <summary>
    /// The pieces, which are not buildings.
    /// </summary>
    private readonly ConveyorPieces _pieces;

    /// <summary>
    /// How far the buildings are from the pieces.
    /// </summary>
    private readonly BuildingWalls _walls;

    /// <summary>
    /// How high the pieces are.
    /// </summary>
    private readonly PieceModels _models;

    /// <summary>
    /// The place in the building of the last item that each grabber took, in Unity's world. Null when it had no model.
    /// </summary>
    private readonly Dictionary<Cell, Vector3?> _takenFrom = new();

    /// <summary>
    /// Creates the access to the game's buildings.
    /// </summary>
    /// <param name="items">The game's item types.</param>
    /// <param name="pieces">The pieces, which are not buildings.</param>
    /// <param name="walls">How far the buildings are from the pieces.</param>
    /// <param name="models">How high the pieces are.</param>
    public MachineAccess(
        ItemCatalog items,
        ConveyorPieces pieces,
        BuildingWalls walls,
        PieceModels models
    )
    {
        _items = items;
        _pieces = pieces;
        _walls = walls;
        _models = models;
    }

    /// <summary>
    /// Returns the actors that can own a storage, together with their children.
    /// </summary>
    /// <param name="actorIds">IDs of the actors in a cell.</param>
    private static List<int> WithChildren(IEnumerable<int> actorIds)
    {
        var owners = new List<int>();
        foreach (int actorId in actorIds.Where(StorageActors.CanOwnStorage))
        {
            AddOnce(
                owners,
                actorId
            );
            var children = new Il2CppSystem.Collections.Generic.List<int>();
            Actor.GetChildrenNested(
                actorId,
                ref children
            );
            for (int i = 0; children != null && i < children.Count; i++)
            {
                if (StorageActors.CanOwnStorage(children[i]))
                {
                    AddOnce(
                        owners,
                        children[i]
                    );
                }
            }
        }

        return owners;
    }

    /// <summary>
    /// Adds an actor to a list unless it is already in there.
    /// </summary>
    /// <param name="owners">The list.</param>
    /// <param name="actorId">The actor's ID.</param>
    private static void AddOnce(
        List<int> owners,
        int actorId
    )
    {
        if (!owners.Contains(actorId))
        {
            owners.Add(actorId);
        }
    }

    /// <summary>
    /// Returns the input or output storages of producers and shops, or all storages of other buildings.
    /// </summary>
    /// <param name="owners">IDs of the building's actors.</param>
    /// <param name="forInput">True for storages to put items into, false for ones to take items from.</param>
    private static List<int> StoragesOf(
        List<int> owners,
        bool forInput
    )
    {
        var storages = new List<int>();
        bool hasInventory = false;
        foreach (int owner in owners)
        {
            if (!InventoryModuleHelper.HasInventory(owner))
            {
                continue;
            }

            hasInventory = true;
            int storageId = forInput ? InventoryModuleHelper.GetInputStorage(owner) : InventoryModuleHelper.GetOutputStorage(owner);
            if (IsUsable(
                storageId,
                forInput
            ))
            {
                AddOnce(
                    storages,
                    storageId
                );
            }
        }

        if (hasInventory)
        {
            return storages;
        }

        foreach (int owner in owners)
        {
            if (IsUsable(
                owner,
                forInput
            ))
            {
                storages.Add(owner);
            }
        }

        return storages;
    }

    /// <summary>
    /// Returns true when belts may use a storage. Infinite ones are left out, and nothing is taken out of construction
    /// sites.
    /// </summary>
    /// <param name="storageId">The storage's actor ID.</param>
    /// <param name="forInput">True to put items in, false to take items out.</param>
    private static bool IsUsable(
        int storageId,
        bool forInput
    )
    {
        if (storageId <= 0 || !StorageModule.Components.Has(storageId))
        {
            return false;
        }

        StorageModule source = StorageModule.Components.Get(storageId)?.Source;
        return source != null
            && !source.IsInfiniteStorage
            && (forInput || source.m_storageType != StorageModule.EStorageType.CalculatedFromConstruction);
    }

    /// <summary>
    /// Returns how many of an item a building still wants, by its orders to couriers. Plain storage has no limit.
    /// </summary>
    /// <param name="owners">IDs of the building's actors.</param>
    /// <param name="storageId">The storage's actor ID.</param>
    /// <param name="type">The item type.</param>
    private static int NeededIn(
        List<int> owners,
        int storageId,
        ItemActorType type
    )
    {
        foreach (int owner in owners)
        {
            if (!CourierClientModule.Components.Has(owner))
            {
                continue;
            }

            CourierOrderDistribution.Instance?.UpdateCourierClient(owner);
            CourierClientModule.Component.ItemRequestInfo requests = CourierClientModule.Components.Get(owner)?.Requests;
            if (requests?.OutstandingItemTotals != null && requests.StorageActorId == storageId)
            {
                return requests.OutstandingItemTotals.ContainsKey(type) ? Math.Max(
                    0,
                    requests.OutstandingItemTotals[type]
                ) : 0;
            }
        }

        return int.MaxValue;
    }

    /// <summary>
    /// Sets the place in the building of the last item that a grabber took. Guests hear it from the host.
    /// </summary>
    /// <param name="belt">The cell of the grabber.</param>
    /// <param name="place">The place in Unity's world.</param>
    public void SetPlaceTaken(
        Cell belt,
        Vector3 place
    )
    {
        _takenFrom[belt] = place;
    }

    /// <summary>
    /// Returns true when a piece can put items into a cell or take items from it.
    /// </summary>
    /// <param name="belt">The cell of the piece.</param>
    /// <param name="machine">The cell.</param>
    /// <param name="forInput">True to put items in, false to take items out.</param>
    /// <param name="owners">IDs of the actors the building consists of.</param>
    public bool IsBuilding(
        Cell belt,
        Cell machine,
        bool forInput,
        out List<int> owners
    )
    {
        return FindStorages(
            belt,
            machine,
            forInput,
            out owners
        ).Count > 0;
    }

    /// <summary>
    /// Returns the place in the building of the last item that a grabber took, in Unity's world, or null when that is
    /// not known.
    /// </summary>
    /// <param name="belt">The cell of the grabber.</param>
    public Vector3? PlaceTaken(Cell belt)
    {
        return _takenFrom.TryGetValue(
            belt,
            out Vector3? place
        ) ? place : null;
    }

    /// <summary>
    /// Returns how far an item travels from a piece until the building takes it, in cells, or null without a building.
    /// </summary>
    /// <param name="belt">The cell of the piece that delivers.</param>
    /// <param name="machine">The cell of the building.</param>
    public float? WallAt(
        Cell belt,
        Cell machine
    )
    {
        return _walls.At(
            belt,
            machine,
            BeltSizes.StraightReach
        ) is float wall ? BeltSizes.HandOverAt(wall) : null;
    }

    /// <summary>
    /// Returns how many items a building would take now. A building with room for one may turn out to have none for the
    /// rest, because the game only tells about one.
    /// </summary>
    /// <param name="belt">The cell of the piece that delivers.</param>
    /// <param name="machine">The cell of the building.</param>
    /// <param name="itemName">The item's asset name.</param>
    /// <param name="count">The most items to put in.</param>
    public int RoomFor(
        Cell belt,
        Cell machine,
        string itemName,
        int count
    )
    {
        ItemActorType type = _items.Find(itemName);
        if (type == null)
        {
            return 0;
        }

        int room = 0;
        foreach (int storageId in FindStorages(
            belt,
            machine,
            forInput: true,
            out List<int> owners
        ))
        {
            if (room < count && StorageModule.Component.CanAdd(
                storageId,
                type,
                out StorageModule.Component.EAddStatus _
            ))
            {
                room += Math.Min(
                    count - room,
                    NeededIn(
                        owners,
                        storageId,
                        type
                    )
                );
            }
        }

        return room;
    }

    /// <summary>
    /// Puts items into a building and returns how many it took.
    /// </summary>
    /// <param name="belt">The cell of the piece that delivers.</param>
    /// <param name="machine">The cell of the building.</param>
    /// <param name="itemName">The item's asset name.</param>
    /// <param name="count">The most items to put in.</param>
    public int TryInsert(
        Cell belt,
        Cell machine,
        string itemName,
        int count
    )
    {
        ItemActorType type = _items.Find(itemName);
        if (type == null)
        {
            return 0;
        }

        float height = ItemCatalog.HeightOf(type);
        float surface = _models.LiftAt(belt) + BeltSizes.Surface;
        TownGrid.TryGetPointBetween(
            belt,
            machine,
            WallAt(
                belt,
                machine
            ) ?? BeltSizes.StraightReach,
            out Vector3 floor
        );
        int inserted = 0;
        foreach (int storageId in FindStorages(
            belt,
            machine,
            forInput: true,
            out List<int> owners
        ))
        {
            int limit = Math.Min(
                count,
                inserted + Math.Min(
                    count,
                    NeededIn(
                        owners,
                        storageId,
                        type
                    )
                )
            );
            while (inserted < limit && StorageActors.TryGive(
                storageId,
                type,
                floor + (Vector3.up * (surface + ((inserted + 0.5f) * height)))
            ))
            {
                inserted++;
            }
        }

        return inserted;
    }

    /// <summary>
    /// Takes one item out of a building and returns its asset name, or null when there is none.
    /// </summary>
    /// <param name="belt">The cell of the grabber.</param>
    /// <param name="machine">The cell of the building.</param>
    /// <param name="filter">Asset name of the only item to take, or null for any item.</param>
    public string TryTake(
        Cell belt,
        Cell machine,
        string filter
    )
    {
        ItemActorType wanted = filter == null ? null : _items.Find(filter);
        if (filter != null && wanted == null)
        {
            return null;
        }

        foreach (int storageId in FindStorages(
            belt,
            machine,
            forInput: false,
            out List<int> _
        ))
        {
            StorageModule.Component storage = StorageModule.Components.Get(storageId);
            if (storage == null || storage.ItemCount == 0 || (wanted != null && !storage.Contains(wanted)))
            {
                continue;
            }

            ItemActorType type = wanted ?? storage.TopActorType;
            if (StorageActors.TryTake(
                storage,
                type,
                out Vector3? place
            ))
            {
                _takenFrom[belt] = place - (Vector3.up * (ItemCatalog.HeightOf(type) / 2f));
                return _items.NameOf(type);
            }
        }

        return null;
    }

    /// <summary>
    /// Returns the IDs of the storages a belt connects to in a cell.
    ///
    /// A building that also covers the belt's own cell only counts when there is no other and the cell is solid. The
    /// belt then stands on that building's ground, such as a workshop's yard.
    /// </summary>
    /// <param name="belt">The cell of the piece.</param>
    /// <param name="machine">The cell of the building.</param>
    /// <param name="forInput">True for storages to put items into, false for ones to take items from.</param>
    /// <param name="owners">IDs of the actors the storages belong to.</param>
    private List<int> FindStorages(
        Cell belt,
        Cell machine,
        bool forInput,
        out List<int> owners
    )
    {
        List<int> actors = TownGrid.ActorsAt(machine);
        List<int> present = actors.FindAll(actorId => !_pieces.TryGetKind(
            actorId,
            out BeltKind _
        ));
        HashSet<int> around = new(TownGrid.ActorsAt(belt));
        owners = WithChildren(present.Where(actorId => !around.Contains(actorId)));
        List<int> storages = StoragesOf(
            owners,
            forInput
        );
        if (storages.Count > 0 || present.Count < actors.Count || TownGrid.IsWalkable(machine))
        {
            return storages;
        }

        owners = WithChildren(present);
        return StoragesOf(
            owners,
            forInput
        );
    }
}
