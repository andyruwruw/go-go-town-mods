using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors.Categories;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Categories;
using Core.Common;
using Core.Grids;
using Core.Localization;
using Core.Recipes;
using GoGoTownMods.CustomPlaceables.BuildMenu;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace GoGoTownMods.CustomPlaceables.Props;

/// <summary>
/// Makes props for mods to fill in, and adds what they left out.
/// </summary>
internal sealed class PropFactory
{
    /// <summary>
    /// The props of the game to copy from.
    /// </summary>
    private readonly PlainProps _plain;

    /// <summary>
    /// The menus.
    /// </summary>
    private readonly CategoryBook _categories;

    /// <summary>
    /// Makes texts the game's menus can show.
    /// </summary>
    private readonly MenuTexts _texts;

    /// <summary>
    /// Starts without props.
    /// </summary>
    /// <param name="plain">The props of the game to copy from.</param>
    /// <param name="categories">The menus.</param>
    /// <param name="texts">Makes texts the game's menus can show.</param>
    public PropFactory(
        PlainProps plain,
        CategoryBook categories,
        MenuTexts texts
    )
    {
        _plain = plain;
        _categories = categories;
        _texts = texts;
    }

    /// <summary>
    /// Sets the cells a prop covers and blocks.
    /// </summary>
    /// <param name="prop">The prop.</param>
    /// <param name="cells">The cells.</param>
    /// <param name="isSolid">Whether it blocks the way.</param>
    public static void SetFootprint(
        PropActorType prop,
        IEnumerable<Vector2Int> cells,
        bool isSolid
    )
    {
        var covered = new Il2CppSystem.Collections.Generic.List<Vector2Int>();
        var blocked = new Il2CppSystem.Collections.Generic.List<FootprintModule.FootprintData<FootprintModule.FootprintColliderFlag>>();
        foreach (Vector2Int cell in cells.Distinct())
        {
            covered.Add(cell);
            if (isSolid)
            {
                blocked.Add(new FootprintModule.FootprintData<FootprintModule.FootprintColliderFlag>
                {
                    Coordinate = cell,
                    Data = FootprintModule.FootprintColliderFlag.ALL,
                });
            }
        }

        if (covered.Count == 0)
        {
            throw new ArgumentException("A footprint needs at least one cell.");
        }

        // New lists for the rest, in case the copy shares them with the prop it was made from.
        FootprintModule footprint = PlainProps.Module<FootprintModule>(prop);
        footprint.GridFootprint = covered;
        footprint.Colliders = blocked;
        footprint.CollisionShapes = new Il2CppSystem.Collections.Generic.List<GridColliderShape>();
        footprint.Costs = new Il2CppSystem.Collections.Generic.List<FootprintModule.FootprintData<int>>();
        footprint.SafeSpaces = new Il2CppSystem.Collections.Generic.List<Vector2Int>();
    }

    /// <summary>
    /// Makes a plain prop as a copy of the game's simplest one.
    /// </summary>
    public PropActorType Create()
    {
        PropActorType plain = _plain.Simplest;
        PropActorType prop = UnityEngine.Object.Instantiate(plain);
        if (PlainProps.Module<FootprintModule>(prop).Pointer == PlainProps.Module<FootprintModule>(plain).Pointer)
        {
            // Changing it would change the game's own prop.
            throw new InvalidOperationException("The game's props can't be copied.");
        }

        prop.m_displayName = LocalizedString.Empty;
        prop.m_displayDescription = LocalizedString.Empty;
        prop.m_displayTag = LocalizedString.Empty;
        prop.m_showInCollections = false;
        prop.m_CanDelete = true;
        prop.m_canMove = true;
        prop.m_canRotate = true;
        prop.m_useCanModifyFlag = false;
        prop.m_canPlaceOutsideZones = true;
        prop.m_placementCost = 0;
        prop.m_constructionCost = new Il2CppReferenceArray<Recipe.Ingredient>(0);
        prop.m_constructionZones = new Il2CppReferenceArray<PropActorType.ConstructionZone>(0);
        prop.m_constructionDuration = 0;
        prop.CanBeReplacedBy = new Il2CppReferenceArray<PropActorType>(0);
        prop.TerrainRules = new Il2CppSystem.Collections.Generic.List<FootprintModule.FootprintData<PropActorType.CellTerrainRule>>();
        prop.m_inventoryCategory = _categories.ModdedObjects;
        prop.PropCategory = new UIDCollectionBase<ActorCategoryCollection_Props.Data>.Ref();
        PlainProps.Module<IconModule>(prop).m_iconSprite = null;
        PlainProps.Module<VisualModule>(prop).VisualModeType = null;
        SetFootprint(
            prop,
            new[] { new Vector2Int() },
            false
        );
        return prop;
    }

    /// <summary>
    /// Fills in what a mod left out, or throws when the game could not show the prop.
    /// </summary>
    /// <param name="id">The prop's ID, for a name if it has none.</param>
    /// <param name="prop">The prop as the mod made it.</param>
    public void Complete(
        string id,
        PropActorType prop
    )
    {
        if (PlainProps.Module<IconModule>(prop) == null || PlainProps.Module<VisualModule>(prop)?.VisualModeType == null)
        {
            throw new InvalidOperationException("it needs an IconModule, and a VisualModule with a VisualModeType");
        }

        if (prop.m_inventoryCategory == null)
        {
            prop.m_inventoryCategory = _categories.ModdedObjects;
        }

        prop.m_displayName = _texts.OrElse(
            prop.m_displayName,
            id
        );
        prop.m_displayDescription = _texts.OrElse(
            prop.m_displayDescription,
            "Added by a mod."
        );

        if (prop.m_constructionCost?.Length > 0 && !(prop.m_constructionZones?.Length > 0))
        {
            AddConstructionSite(prop);
        }
    }

    /// <summary>
    /// Gives a prop the tag and picture of its menu, or the menu the picture of the prop, if they have none.
    ///
    /// Only once all props are made, because the function of any of them can fill in the menu.
    /// </summary>
    /// <param name="prop">A completed prop.</param>
    public void FillInFromMenu(PropActorType prop)
    {
        InventoryCategorySO menu = prop.m_inventoryCategory;
        IconModule icon = PlainProps.Module<IconModule>(prop);
        prop.m_displayTag = prop.m_displayTag.IsEmpty ? menu.Title : prop.m_displayTag;
        icon.m_iconSprite ??= menu.Icon ?? _categories.ModdedObjects.Icon;
        menu.Icon ??= icon.m_iconSprite;
        VisualModule.VisualModeSelectable looks = PlainProps.Module<VisualModule>(prop).VisualModeType.TryCast<VisualModule.VisualModeSelectable>();
        for (int i = 0; i < looks?.Visuals.Length; i++)
        {
            looks.Visuals[i].m_icon ??= icon.m_iconSprite;
        }
    }

    /// <summary>
    /// Gives a prop that is built from materials the construction site of a prop of the game.
    /// </summary>
    /// <param name="prop">The prop.</param>
    private void AddConstructionSite(PropActorType prop)
    {
        PropActorType built = _plain.FindBuilt(prop);
        prop.m_constructionZones = built.m_constructionZones;
        if (prop.m_constructionDuration == 0)
        {
            prop.m_constructionDuration = built.m_constructionDuration;
        }
    }
}
