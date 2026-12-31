using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Actions.Positions;
using Core.Actors.Actions.Positions.Queue;
using Core.Actors.Categories;
using Core.Actors.Managed;
using Core.Actors.Modules;
using Core.Actors.Modules.Inventories;
using Core.Actors.Modules.Types;
using Core.Actors.Types;
using Core.Common;
using Core.Data;
using Core.GameLogic;
using Core.Items;
using Core.Types;
using GoGoTownMods.ConveyorBelts.Core;
using GoGoTownMods.CustomPlaceables;
using GoGoTownMods.Shared;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Gives pieces with settings the same modules as the game's own buildings, and reads what players set.
///
/// The amount of a stacker or splitter is an output setting, like that of a producer. The items of a smart grabber or
/// sorter are slots, like those of a vending machine. The game shows both in its Manage menu, stores them, and sends
/// them to the other players.
/// </summary>
public sealed class PieceModules
{
    /// <summary>
    /// The game's items.
    /// </summary>
    private readonly ItemCatalog _items;

    /// <summary>
    /// True once the actions were looked for.
    /// </summary>
    private bool _areActionsKnown;

    /// <summary>
    /// The action that opens the Manage menu, or null when the game has none.
    /// </summary>
    private ActionsModule.ActionDefinition _manage;

    /// <summary>
    /// The action to pick up an item from the ground, or null when the game has none.
    /// </summary>
    private ActionsModule.ActionDefinition _pickUp;

    /// <summary>
    /// The game's action to put an item into a storage, or null.
    /// </summary>
    private ActionsModule.ActionDefinition _place;

    /// <summary>
    /// Creates it. Nothing is read from the game until a piece is made.
    /// </summary>
    /// <param name="items">The game's items.</param>
    public PieceModules(ItemCatalog items)
    {
        _items = items;
    }

    /// <summary>
    /// Sets the item of a slot, for all players.
    /// </summary>
    /// <param name="actorId">The actor ID of a smart grabber or sorter.</param>
    /// <param name="slot">The number the game knows the slot by.</param>
    /// <param name="item">The item, or null for any item.</param>
    public static void SetItem(
        int actorId,
        int slot,
        ItemActorType item
    )
    {
        InventoryModuleBase<ItemActorType>.Component component = InventoryModuleBase<ItemActorType>.Components.Get(actorId);
        component.m_slots[slot] = item;
        component.Commit(true);
    }

    /// <summary>
    /// Returns the amount set on a stacker or splitter, and 1 for other pieces.
    /// </summary>
    /// <param name="actorId">The actor ID.</param>
    /// <param name="kind">The kind of piece.</param>
    private static int ReadAmount(
        int actorId,
        BeltKind kind
    )
    {
        int index = StackSizes.DefaultIndex(kind);
        if (ManagedOutputModule.Components.Has(actorId))
        {
            ManagedOutputModule.Component component = ManagedOutputModule.Components.Get(actorId);
            OutputSO.OutputData data = component.Data;
            index = component.Source.OutputData.GetValue(
                actorId,
                ref data
            );
        }

        return StackSizes.At(
            kind,
            index
        );
    }

    /// <summary>
    /// Creates the setting for the amount of a stacker or splitter. Its values are the positions in
    /// <see cref="StackSizes"/>.
    /// </summary>
    /// <param name="kind">Stacker or splitter.</param>
    private static ManagedOutputModule CreateAmount(BeltKind kind)
    {
        OutputSO output = ScriptableObject.CreateInstance<OutputSO>();
        output.hideFlags = HideFlags.DontUnloadUnusedAsset;
        output.OutputRange = new IntRange
        {
            Min = 0,
            Max = StackSizes.For(kind).Count - 1,
        };
        output.OutputDefault = StackSizes.DefaultIndex(kind);
        output.TitleString = CustomPlaceablesApi.Text(PieceText.Setting(kind));
        output.OffString = CustomPlaceablesApi.Text(string.Empty);
        output.EntryString = CustomPlaceablesApi.Text(string.Empty);
        output.EntryIcons = new Il2CppReferenceArray<Sprite>(0);
        return new ManagedOutputModule
        {
            Name = "Amount",
            OutputData = output,
            ForceManageMenu = true,
        };
    }

    /// <summary>
    /// Takes the cell of a piece out of the paths that residents can choose. Players don't follow paths, so they can
    /// still walk on it.
    /// </summary>
    /// <param name="prop">The prop of the piece.</param>
    private static PathCollisionModule KeepResidentsOff(PropActorType prop)
    {
        // The game only looks at the paths of a cell again when a prop on it has solid sides or costs like these.
        var costs = new Il2CppSystem.Collections.Generic.List<FootprintModule.FootprintData<int>>();
        costs.Add(new FootprintModule.FootprintData<int>
        {
            Coordinate = Vector2Int.zero,
            Data = 1,
        });
        prop.GetModule<FootprintModule>().Costs = costs;
        return new PathCollisionModule
        {
            Name = "Path Collision",
            OverridePathCosts = 0,
        };
    }

    /// <summary>
    /// The number the game knows the action to pick up an item by, or null when there is none.
    /// </summary>
    public int? PickUpId { get; private set; }

    /// <summary>
    /// The number the game knows the action to place items by, or null.
    /// </summary>
    public int? PlaceId { get; private set; }

    /// <summary>
    /// Adds the modules a piece needs for its settings, for what players can do with it, and to keep residents off it.
    /// </summary>
    /// <param name="prop">The prop of the piece.</param>
    /// <param name="kind">The kind of piece.</param>
    public void AddTo(
        PropActorType prop,
        BeltKind kind
    )
    {
        var added = new List<ActorModule> { KeepResidentsOff(prop) };
        bool hasSettings = false;
        if (StackSizes.For(kind).Count > 0)
        {
            added.Add(CreateAmount(kind));
            hasSettings = true;
        }

        if (ItemSlots.Of(kind).Count > 0)
        {
            added.Add(CreateSlots(kind));
            hasSettings = true;
        }

        FindActions();
        var actions = new List<ActionsModule.ActionDefinition> { _pickUp, _place };
        if (hasSettings)
        {
            added.Add(new ManagerModule
            {
                Name = "Manager",
            });
            actions.Add(_manage);
        }

        actions.RemoveAll(action => action == null);
        if (actions.Count > 0)
        {
            added.Add(new ActionsModule
            {
                Name = "Actions",
                Positions = new Il2CppReferenceArray<ActionPosition>(0),
                Queues = new Il2CppReferenceArray<ActionQueue>(0),
                m_actions = actions.ToArray(),
            });
        }

        prop.m_modules = prop.m_modules.Concat(added).ToArray();
    }

    /// <summary>
    /// Returns what is set on a placed piece.
    /// </summary>
    /// <param name="actorId">The actor ID.</param>
    /// <param name="kind">The kind of piece.</param>
    public PieceSetup Read(
        int actorId,
        BeltKind kind
    )
    {
        VisualModule.VisualModeSelectable.TryGetVariationIndex(
            actorId,
            out int look
        );
        return new PieceSetup
        {
            Look = PieceLooks.Clamp(
                kind,
                look
            ),
            Amount = ReadAmount(
                actorId,
                kind
            ),
            Items = ReadItems(
                actorId,
                kind
            ),
        };
    }

    /// <summary>
    /// Returns the items set on a smart grabber or sorter, by side.
    /// </summary>
    /// <param name="actorId">The actor ID.</param>
    /// <param name="kind">The kind of piece.</param>
    private Dictionary<Side, string> ReadItems(
        int actorId,
        BeltKind kind
    )
    {
        var items = new Dictionary<Side, string>();
        if (ItemSlots.Of(kind).Count == 0 || !InventoryModuleBase<ItemActorType>.Components.Has(actorId))
        {
            return items;
        }

        Il2CppSystem.Collections.Generic.Dictionary<int, ItemActorType> slots = InventoryModuleBase<ItemActorType>.Components.Get(actorId).m_slots;
        foreach (Side side in ItemSlots.Of(kind))
        {
            int slot = ItemSlots.IdOf(side);
            ItemActorType item = slots?.ContainsKey(slot) == true ? slots[slot] : null;
            if (item != null)
            {
                items[side] = _items.NameOf(item);
            }
        }

        return items;
    }

    /// <summary>
    /// Creates the empty slots for the items of a smart grabber or sorter. Players can choose from all items they have
    /// come across.
    /// </summary>
    /// <param name="kind">Smart grabber or sorter.</param>
    private ItemInventoryModule CreateSlots(BeltKind kind)
    {
        ItemCollection all = ScriptableObject.CreateInstance<ItemCollection>();
        all.hideFlags = HideFlags.DontUnloadUnusedAsset;
        all.m_collection = new Il2CppReferenceArray<ItemActorType>(_items.All().ToArray());
        return new ItemInventoryModule
        {
            Name = "Items",
            m_canBeModified = true,
            m_slots = ItemSlots.Of(kind).Select(side => new InventoryModuleBase<ItemActorType>.Slot
            {
                GUID = ItemSlots.IdOf(side),
            }).ToArray(),
            m_validItems = all,
            m_validCategories = new Il2CppReferenceArray<UIDCollectionBase<ActorCategoryCollection_Items.Data>.Ref>(0),
            m_onlyShowKnownItems = true,
            Storage = new ChildRef
            {
                m_moduleId = ChildRef.NONE,
            },
        };
    }

    /// <summary>
    /// Looks for the actions to open the Manage menu and to pick up an item, once.
    /// </summary>
    private void FindActions()
    {
        if (_areActionsKnown)
        {
            return;
        }

        _areActionsKnown = true;
        GlobalVars_Logic logic = GlobalVars.Get<GlobalVars_Logic>();
        _pickUp = logic?.PickUpAction;
        PickUpId = _pickUp?.GUID;
        _place = logic?.Storage_Place;
        PlaceId = _place?.GUID;
        if (_pickUp == null || _place == null)
        {
            ModPlugin.Logger.LogError("The game has no action to pick up or to place items, so players can't do that on conveyors.");
        }

        _manage = ManageAction.Find();
        if (_manage == null)
        {
            ModPlugin.Logger.LogError("The game has no action that opens its Manage menu, so amounts and items may be impossible to set.");
        }
        else
        {
            ModPlugin.Logger.LogInfo($"Pieces open the Manage menu with the action {_manage.DebugName}.");
        }
    }
}
