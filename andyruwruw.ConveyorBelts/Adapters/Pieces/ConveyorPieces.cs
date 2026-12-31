using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Categories;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Commands;
using Core.Networking;
using Core.Recipes;
using GoGoTownMods.ConveyorBelts.Core;
using GoGoTownMods.CustomPlaceables;
using GoGoTownMods.SaveData;
using GoGoTownMods.Shared;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// The pieces as props of the game, with their prices, models, and the menu they are in.
/// </summary>
public sealed class ConveyorPieces
{
    /// <summary>
    /// Every kind of piece, in the order of the menu.
    /// </summary>
    private static readonly BeltKind[] Kinds = Enum.GetValues<BeltKind>();

    /// <summary>
    /// The mod's settings.
    /// </summary>
    private readonly ConveyorSettings _settings;

    /// <summary>
    /// The game's items.
    /// </summary>
    private readonly ItemCatalog _items;

    /// <summary>
    /// The game's recipes, for the raw ingredients of teleporters.
    /// </summary>
    private readonly RecipeBook _recipes = new();

    /// <summary>
    /// The models of the pieces.
    /// </summary>
    private readonly BeltLook _look;

    /// <summary>
    /// The parts of the props that hold the settings of the pieces.
    /// </summary>
    private readonly PieceModules _modules;

    /// <summary>
    /// The registered props by kind of piece.
    /// </summary>
    private readonly Dictionary<BeltKind, ModdedProp> _props = new();

    /// <summary>
    /// The kinds of piece by the address of their prop.
    /// </summary>
    private readonly Dictionary<IntPtr, BeltKind> _kinds = new();

    /// <summary>
    /// The picture of the group the pieces are in, or null until the first piece is made.
    /// </summary>
    private Sprite _menuIcon;

    /// <summary>
    /// Creates the pieces. Call <see cref="Register"/> to add them to the game.
    /// </summary>
    /// <param name="settings">The mod's settings.</param>
    /// <param name="items">The game's items.</param>
    /// <param name="look">The models of the pieces.</param>
    public ConveyorPieces(
        ConveyorSettings settings,
        ItemCatalog items,
        BeltLook look
    )
    {
        _settings = settings;
        _items = items;
        _look = look;
        _modules = new PieceModules(items);
    }

    /// <summary>
    /// The registered props.
    /// </summary>
    public IEnumerable<ModdedProp> Props => _props.Values;

    /// <summary>
    /// The number the game knows the action to pick up an item by, or null when the pieces don't have it.
    /// </summary>
    public int? PickUpId => _modules.PickUpId;

    /// <summary>
    /// The number the game knows the action to place items by, or null.
    /// </summary>
    public int? PlaceId => _modules.PlaceId;

    /// <summary>
    /// Returns a piece as it was registered.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    public ModdedProp PropOf(BeltKind kind)
    {
        return _props[kind];
    }

    /// <summary>
    /// Returns the prop of a piece, or null when it could not be added to the game.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    public PropActorType TypeOf(BeltKind kind)
    {
        return _props[kind].Type;
    }

    /// <summary>
    /// Adds the pieces to the game. Call this once while the plugin loads.
    /// </summary>
    public void Register()
    {
        foreach (BeltKind kind in Kinds)
        {
            _props[kind] = CustomPlaceablesApi.RegisterProp(
                PluginInfo.Guid,
                PieceIds.Of(kind),
                () => Create(kind),
                () => _settings.IsEnabled
            );
        }

        CustomPlaceablesApi.PropsAdded += UpdatePrices;
    }

    /// <summary>
    /// Finds the kind of piece an actor type is, or returns false when it is something else.
    /// </summary>
    /// <param name="type">The actor type, or null.</param>
    /// <param name="kind">The kind of piece.</param>
    public bool TryGetKind(
        ActorType type,
        out BeltKind kind
    )
    {
        kind = default;
        return type != null && _kinds.TryGetValue(
            type.Pointer,
            out kind
        );
    }

    /// <summary>
    /// Finds the kind of piece an actor is, or returns false when it is something else.
    /// </summary>
    /// <param name="actorId">The actor ID.</param>
    /// <param name="kind">The kind of piece.</param>
    public bool TryGetKind(
        int actorId,
        out BeltKind kind
    )
    {
        return TryGetKind(
            ActorManager.Instance?.GetActorType(actorId),
            out kind
        );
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
        return _modules.Read(
            actorId,
            kind
        );
    }

    /// <summary>
    /// Sets the item a command chooses for a slot of a piece, or returns false when the game has to run the command.
    /// </summary>
    /// <param name="command">The command.</param>
    public bool TrySetItem(CommandBase command)
    {
        CMD_EquipManagedItem_Item choice = command.TryCast<CMD_EquipManagedItem_Item>();
        if (choice == null
            || NetworkState.IsOnlineCoopClient
            || !TryGetKind(
                choice.TargetId,
                out BeltKind kind
            )
            || !ItemSlots.Of(kind).Any(side => ItemSlots.IdOf(side) == choice.SlotId)
            || !choice.CanExecute())
        {
            return false;
        }

        PieceModules.SetItem(
            choice.TargetId,
            choice.SlotId,
            choice.Data
        );
        return true;
    }

    /// <summary>
    /// Gives the props the prices from the settings. The game reads them whenever something is built or deleted.
    /// </summary>
    public void UpdatePrices()
    {
        foreach (BeltKind kind in Kinds.Where(kind => TypeOf(kind) != null))
        {
            SetPrice(
                TypeOf(kind),
                PriceOf(kind)
            );
        }
    }

    /// <summary>
    /// Makes the prop of a piece.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    private PropActorType Create(BeltKind kind)
    {
        PropActorType prop = CustomPlaceablesApi.CreateProp();
        prop.m_displayName = CustomPlaceablesApi.Text(PieceText.Name(kind));
        prop.m_displayDescription = CustomPlaceablesApi.Text(PieceText.Description(kind));
        prop.m_inventoryCategory = CustomPlaceablesApi.FindInventoryCategory("InventoryCategorySO_Build_Props");
        prop.PropCategory = CustomPlaceablesApi.AddPropCategory(
            PluginInfo.Guid,
            "conveyors",
            new ActorCategoryCollection_Props.Data
            {
                DisplayName = CustomPlaceablesApi.Text("Conveyor Belts"),
                CustomIcon = CustomPlaceablesApi.Icon(_menuIcon ??= PieceIcon.CreateMenu()),
                Parent = CustomPlaceablesApi.FindPropCategory("Storage"),
            }
        );
        prop.GetModule<IconModule>().m_iconSprite = CustomPlaceablesApi.Icon(PieceIcon.Create(
            kind,
            0
        ));
        prop.GetModule<VisualModule>().VisualModeType = CreateLooks(kind);
        _modules.AddTo(
            prop,
            kind
        );

        // Without a material here, CustomPlaceablesApi would leave out what a construction site needs. The player's
        // prices follow as soon as all pieces are made.
        SetPrice(
            prop,
            BeltPrices.Default(kind)
        );
        _kinds[prop.Pointer] = kind;
        return prop;
    }

    /// <summary>
    /// Makes the models of a piece: one, or one for each of its <see cref="PieceLooks"/>.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    private VisualModule.VisualMode CreateLooks(BeltKind kind)
    {
        int count = PieceLooks.Count(kind);
        if (count == 1)
        {
            return new VisualModule.VisualModeSingle
            {
                Visual = CustomPlaceablesApi.Model(() => _look.Create(
                    kind,
                    0
                )),
            };
        }

        return new VisualModule.VisualModeSelectable
        {
            Visuals = Enumerable.Range(
                0,
                count
            ).Select(look => new VisualModule.VisualModeSelectable.Data
            {
                Visual = CustomPlaceablesApi.Model(() => _look.Create(
                    kind,
                    look
                )),
                m_icon = CustomPlaceablesApi.Icon(PieceIcon.Create(
                    kind,
                    look
                )),
            }).ToArray(),
        };
    }

    /// <summary>
    /// Returns the price of a piece from the settings.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    private Cost PriceOf(BeltKind kind)
    {
        IReadOnlyList<Ingredient> materials = BeltPrices.Default(kind).Materials;
        if (_settings.UsesRawIngredients(kind))
        {
            materials = RawIngredients.Of(
                materials,
                _recipes.For
            );
        }

        return new Cost(
            _settings.Coins(kind),
            BeltPrices.Scale(
                materials,
                _settings.MaterialPercent(kind)
            )
        );
    }

    /// <summary>
    /// Sets the price of a prop. Without materials, it stands at once.
    /// </summary>
    /// <param name="prop">The prop.</param>
    /// <param name="price">The price.</param>
    private void SetPrice(
        PropActorType prop,
        Cost price
    )
    {
        var materials = new List<Recipe.Ingredient>();
        foreach (Ingredient material in price.Materials)
        {
            ItemActorType item = _items.Find(material.Item);
            if (item == null)
            {
                ModPlugin.Logger.LogWarning($"The game has no item {material.Item}, so pieces don't cost any.");
                continue;
            }

            materials.Add(new Recipe.Ingredient
            {
                Item = item,
                Quantity = material.Amount,
            });
        }

        prop.m_placementCost = price.Coins;
        prop.m_constructionCost = new Il2CppReferenceArray<Recipe.Ingredient>(materials.ToArray());
    }
}
