using System;
using System.Collections.Generic;
using Core.Actors.Categories;
using Core.Actors.Types;
using Core.Categories;
using Core.Common;
using Core.Localization;
using Core.TechTree;
using GoGoTownMods.CustomPlaceables.Core.Props;
using GoGoTownMods.CustomPlaceables.Core.Tech;
using GoGoTownMods.CustomPlaceables.Props;
using GoGoTownMods.SaveData;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GoGoTownMods.CustomPlaceables;

/// <summary>
/// Adds props of mods to the game, so players can build them like the game's own.
///
/// You fill in the classes the game itself uses: <c>PropActorType</c> for a prop, <c>InventoryCategorySO</c> for a
/// menu, <c>TechTreeSO.Package</c> for something the Tech app sells. The methods here make those, put them where the
/// game looks for its own, and turn your texts, pictures, and models into what their fields take.
///
/// To use it, reference andyruwruw.CustomPlaceablesApi.dll and andyruwruw.SaveData.dll without shipping them, and
/// add [BepInDependency(CustomPlaceablesApi.Guid, "&gt;=1.0.0")] to your plugin. Call <see cref="RegisterProp"/> and
/// <see cref="RegisterPackage"/> in Load, and everything else in the functions you give them.
/// </summary>
public static class CustomPlaceablesApi
{
    /// <summary>
    /// This mod's own plugin GUID, for your [BepInDependency].
    /// </summary>
    public const string Guid = PluginInfo.Guid;

    /// <summary>
    /// Whether the game has loaded its assets, so the methods that need them work.
    ///
    /// For mods without props, which have no function of their own that is called at the right time. Stays false when
    /// this mod doesn't work with this version of the game.
    /// </summary>
    public static bool IsReady => Plugin.Service.IsReady;

    /// <summary>
    /// Raised once, when the props of all mods are in the game. The place for what one prop needs another for, such as
    /// <c>CanBeReplacedBy</c>.
    /// </summary>
    public static event Action PropsAdded
    {
        add => Plugin.Service.PropsAdded += value;
        remove => Plugin.Service.PropsAdded -= value;
    }

    /// <summary>
    /// Adds a prop to the game. Call it once per prop, in Load.
    ///
    /// If something goes wrong later, that is only logged, and what already stands in a town stays in its mod data.
    /// </summary>
    /// <param name="modId">Your plugin's GUID.</param>
    /// <param name="id">An ID that no other prop of your mod has. Saves refer to it, so it can never change.</param>
    /// <param name="create">
    /// Makes the prop's type, once, when the game has loaded its assets. Start with <see cref="CreateProp"/>, or with a
    /// copy of any prop of the game.
    /// </param>
    /// <param name="isUnlocked">
    /// Whether players can build it yet, asked all the time. Without it, they can from the start, or once they have
    /// bought a package with it.
    /// </param>
    public static ModdedProp RegisterProp(
        string modId,
        string id,
        Func<PropActorType> create,
        Func<bool> isUnlocked = null
    )
    {
        return Plugin.Service.RegisterProp(
            modId,
            id,
            create ?? throw new ArgumentNullException(nameof(create)),
            isUnlocked
        );
    }

    /// <summary>
    /// Adds a package to the Tech app. What is in it can't be built until the town has bought it. Call it in Load.
    /// </summary>
    /// <param name="modId">Your plugin's GUID.</param>
    /// <param name="id">An ID that no other package of your mod has. Towns remember it, so it can never change.</param>
    /// <param name="tier">
    /// The tier of the tech tree it is in, from 1. A number past the last tier means the last one.
    /// </param>
    /// <param name="create">
    /// Makes the package, once, after all props. Its <c>Contents</c> are <c>PackageContents_Prop</c>s of your props.
    /// Their <c>m_quantity</c> is how many the town may have, or -1 for no limit, which is what you get if you leave it
    /// alone. An <c>EGOCost</c> of 0 becomes the usual price in that tier, and without an <c>Icon</c> it gets one of
    /// the game's.
    /// </param>
    public static void RegisterPackage(
        string modId,
        string id,
        int tier,
        Func<TechTreeSO.Package> create
    )
    {
        Plugin.Service.Tech.Register(
            modId,
            id,
            tier,
            create ?? throw new ArgumentNullException(nameof(create))
        );
    }

    /// <summary>
    /// Lets players buy more of a prop with EGO, like the game's own: in the Tech app's Rebuy tab, and in the build
    /// menu once they have placed all they may have. Call it in Load, and again to change the numbers.
    ///
    /// Only matters for a prop with an <c>m_quantity</c> in a package. The offer is there once the town has bought
    /// that.
    /// </summary>
    /// <param name="prop">What <see cref="RegisterProp"/> returned.</param>
    /// <param name="amount">How many more each purchase adds. A change also counts for earlier purchases.</param>
    /// <param name="cost">The price of the first purchase in EGO.</param>
    /// <param name="increase">How much more each further purchase costs.</param>
    /// <param name="maxCost">The price at which it stops going up, or 0 for never.</param>
    public static void SetRebuy(
        ModdedProp prop,
        int amount,
        int cost,
        int increase = 0,
        int maxCost = 0
    )
    {
        Plugin.Service.Rebuys.Offer(
            prop ?? throw new ArgumentNullException(nameof(prop)),
            new RebuyOffer(
                amount,
                cost,
                increase,
                maxCost
            )
        );
    }

    /// <summary>
    /// Makes a plain prop for you to fill in: one cell that doesn't block the way, free, without a model.
    ///
    /// It is a copy of a simple prop of the game, so everything you leave alone has a value that works. It needs a
    /// <c>VisualModeType</c> in its <c>VisualModule</c>. Everything else is optional.
    /// </summary>
    public static PropActorType CreateProp()
    {
        return Plugin.Service.Ready.Factory.Create();
    }

    /// <summary>
    /// Makes a menu of your own in the build menu, for <c>m_inventoryCategory</c>. The same ID always gives the same
    /// menu. It is hidden while it has nothing to show, and without an <c>Icon</c> it gets that of its first prop.
    /// </summary>
    /// <param name="modId">Your plugin's GUID.</param>
    /// <param name="id">An ID that no other menu of your mod has.</param>
    public static InventoryCategorySO CreateInventoryCategory(
        string modId,
        string id
    )
    {
        return Plugin.Service.Ready.Categories.CreateMenu($"{modId}/{id}");
    }

    /// <summary>
    /// Adds a group of your own to the game's list, for <c>PropCategory</c>. With a <c>Parent</c> it is a group in that
    /// group. The same ID always gives the same group.
    /// </summary>
    /// <param name="modId">Your plugin's GUID.</param>
    /// <param name="id">An ID that no other group of your mod has.</param>
    /// <param name="category">The group. It needs a <c>DisplayName</c>.</param>
    public static UIDCollectionBase<ActorCategoryCollection_Props.Data>.Ref AddPropCategory(
        string modId,
        string id,
        ActorCategoryCollection_Props.Data category
    )
    {
        return Plugin.Service.Ready.Categories.AddGroup(
            $"{modId}/{id}",
            category
        );
    }

    /// <summary>
    /// Finds one of the game's menus for props, for <c>m_inventoryCategory</c>. The game shows a single one,
    /// <c>InventoryCategorySO_Build_Props</c>, and what is in any other is there too. The log lists all names at the
    /// start of the game. If there is none of that name, that is logged, and you get the MODDED OBJECTS tab.
    /// </summary>
    /// <param name="name">The name of the game's asset, not the title players see, in upper or lower case.</param>
    public static InventoryCategorySO FindInventoryCategory(string name)
    {
        return Plugin.Service.Ready.Categories.FindMenu(name);
    }

    /// <summary>
    /// Finds one of the game's groups, for <c>PropCategory</c> or the <c>Parent</c> of a group. The log lists all names
    /// at the start of the game. If there is none of that name, that is logged, and you get an empty reference.
    /// </summary>
    /// <param name="name">The group's <c>m_debugName</c>, in upper or lower case.</param>
    public static UIDCollectionBase<ActorCategoryCollection_Props.Data>.Ref FindPropCategory(string name)
    {
        return Plugin.Service.Ready.Categories.FindGroup(name);
    }

    /// <summary>
    /// Finds any other asset of the game, such as an <c>ItemActorType</c> for <c>m_constructionCost</c>. If there is
    /// none of that name, it logs all names there are, and throws.
    /// </summary>
    /// <typeparam name="T">The game's class for it.</typeparam>
    /// <param name="name">The name of the asset, not the name players see, in upper or lower case.</param>
    public static T Find<T>(string name)
        where T : ScriptableObjectWithGUID
    {
        return Plugin.Service.Ready.Find<T>(name);
    }

    /// <summary>
    /// Sets the cells of a prop to a rectangle, seen from the front when it is not turned.
    /// </summary>
    /// <param name="prop">Your prop.</param>
    /// <param name="width">The number of cells to the right.</param>
    /// <param name="depth">The number of cells to the front.</param>
    /// <param name="isSolid">Whether it blocks the way.</param>
    public static void SetFootprint(
        PropActorType prop,
        int width,
        int depth,
        bool isSolid
    )
    {
        SetFootprint(
            prop,
            GridShape.Rectangle(
                width,
                depth
            ).ConvertAll(cell => new Vector2Int(
                cell.X,
                cell.Y
            )),
            isSolid
        );
    }

    /// <summary>
    /// Sets the cells of a prop in its <c>FootprintModule</c>, and removes what described the shape of the prop it was
    /// copied from.
    /// </summary>
    /// <param name="prop">Your prop.</param>
    /// <param name="cells">The cells it covers when it is not turned. The model stands on (0, 0).</param>
    /// <param name="isSolid">Whether it blocks the way.</param>
    public static void SetFootprint(
        PropActorType prop,
        IEnumerable<Vector2Int> cells,
        bool isSolid
    )
    {
        PropFactory.SetFootprint(
            prop,
            cells,
            isSolid
        );
    }

    /// <summary>
    /// Makes a text the game can show, for example for <c>m_displayName</c>.
    /// </summary>
    /// <param name="text">What players read.</param>
    public static LocalizedString Text(string text)
    {
        return Plugin.Service.Ready.Texts.Get(text);
    }

    /// <summary>
    /// Makes a reference to a picture, for example for the <c>m_iconSprite</c> of an <c>IconModule</c>.
    /// </summary>
    /// <param name="sprite">The picture.</param>
    public static AssetReferenceSprite Icon(Sprite sprite)
    {
        return Plugin.Service.Ready.Assets.AddSprite(sprite);
    }

    /// <summary>
    /// Makes a reference to a model, for the <c>Visual</c> of a <c>VisualModeType</c>.
    ///
    /// Always make the models of a prop in the same order, and new ones last, because towns may remember which one a
    /// placed prop has.
    /// </summary>
    /// <param name="create">
    /// Makes one copy of the model, for example of a prefab. Called for each one the game shows, which it then moves,
    /// turns, and removes. The middle of the cell (0, 0) is at the model's origin, on the floor.
    /// </param>
    public static AssetReferenceGameObject Model(Func<GameObject> create)
    {
        return Plugin.Service.Ready.Assets.AddModel(create ?? throw new ArgumentNullException(nameof(create)));
    }
}
