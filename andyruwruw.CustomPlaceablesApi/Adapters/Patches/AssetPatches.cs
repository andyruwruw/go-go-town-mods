using System;
using Core.Actors;
using Core.UI.Components;
using Core.UI.Visuals;
using Core.Visuals;
using Core.Visuals.Types;
using Core.Visuals.Types.Components;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GoGoTownMods.CustomPlaceables.Patches;

/// <summary>
/// Answers when the game loads a picture or model that a mod made.
/// </summary>
internal static class AssetPatches
{
    /// <summary>
    /// Every patch here. Without one of them, mods' objects would stay invisible or without a picture.
    /// </summary>
    public static readonly Type[] All =
    {
        typeof(ImageLoadPatch),
        typeof(IconDisplayPatch),
        typeof(CommonIconPatch),
        typeof(VisualInstantiatePatch),
        typeof(VisualRequestPatch),
        typeof(VisualPrefetchPatch),
    };
}

/// <summary>
/// Shows a mod's picture in the game's menus.
/// </summary>
[HarmonyPatch(typeof(UIC_AddressableImage), nameof(UIC_AddressableImage.Load), typeof(AssetReferenceSprite))]
internal static class ImageLoadPatch
{
    /// <summary>
    /// Sets the picture directly instead of loading it from the game's files.
    /// </summary>
    /// <param name="__instance">The picture in the menu.</param>
    /// <param name="a_referenceSprite">What it should show.</param>
    private static bool Prefix(
        UIC_AddressableImage __instance,
        AssetReferenceSprite a_referenceSprite
    )
    {
        if (!Plugin.Assets.TryGetSprite(
            a_referenceSprite,
            out Sprite sprite
        ))
        {
            return true;
        }

        __instance.SetImage(
            sprite,
            true
        );
        return false;
    }
}

/// <summary>
/// Shows a mod's picture on signs in the town.
/// </summary>
[HarmonyPatch(typeof(IconDisplay), nameof(IconDisplay.Set), typeof(AssetReferenceSprite))]
internal static class IconDisplayPatch
{
    /// <summary>
    /// Sets the picture directly instead of loading it from the game's files.
    /// </summary>
    /// <param name="__instance">The sign.</param>
    /// <param name="a_sprite">What it should show.</param>
    private static bool Prefix(
        IconDisplay __instance,
        AssetReferenceSprite a_sprite
    )
    {
        if (!Plugin.Assets.TryGetSprite(
            a_sprite,
            out Sprite sprite
        ))
        {
            return true;
        }

        __instance.SetImage(sprite);
        return false;
    }
}

/// <summary>
/// Shows a mod's picture in the game's popups and lists.
/// </summary>
[HarmonyPatch(typeof(UIV_CommonIcon), nameof(UIV_CommonIcon.SetSprite), typeof(AssetReferenceSprite))]
internal static class CommonIconPatch
{
    /// <summary>
    /// Sets the picture directly instead of loading it from the game's files.
    /// </summary>
    /// <param name="__instance">The picture in the menu.</param>
    /// <param name="a_assetReferenceSprite">What it should show.</param>
    private static bool Prefix(
        UIV_CommonIcon __instance,
        AssetReferenceSprite a_assetReferenceSprite
    )
    {
        if (!Plugin.Assets.TryGetSprite(
            a_assetReferenceSprite,
            out Sprite sprite
        ))
        {
            return true;
        }

        __instance.SetSprite(sprite);
        return false;
    }
}

/// <summary>
/// Makes the model of a mod's object, in the town and at the cursor of the build menu.
/// </summary>
[HarmonyPatch(typeof(ActorVisuals), nameof(ActorVisuals.InstantiateVisual))]
internal static class VisualInstantiatePatch
{
    /// <summary>
    /// The middle of a cell, seen from its corner.
    /// </summary>
    private static readonly Vector3 MiddleOfCell = new(
        0.5f,
        0f,
        0.5f
    );

    /// <summary>
    /// Puts the mod's model below an ordinary visual of the game, which then moves and turns it. Built like the visuals
    /// in the game's files: the outer object is at the corner of the cell, and the one in its middle is turned.
    /// </summary>
    /// <param name="__instance">The game's visuals.</param>
    /// <param name="a_type">The type to show.</param>
    /// <param name="a_asset">Which of its looks.</param>
    /// <param name="__result">The visual.</param>
    private static bool Prefix(
        ActorVisuals __instance,
        ActorType a_type,
        AssetReference a_asset,
        ref ActorVisual __result
    )
    {
        if (!Plugin.Assets.HasModel(a_asset))
        {
            return true;
        }

        var holder = new GameObject(a_type.name);
        Transform turned = new GameObject("Mesh").transform;
        turned.SetParent(
            holder.transform,
            false
        );
        turned.localPosition = MiddleOfCell;
        Plugin.Assets.CreateModel(a_asset).transform.SetParent(
            turned,
            false
        );
        __result = holder.AddComponent<ActorVisual>();
        __result.m_rotationTransform = turned;

        // Comes from the game's files otherwise. When it is null, putting the visual away throws halfway, and the build
        // menu can't change tabs or close any more.
        __result.m_maintenanceStates = new Il2CppReferenceArray<ActorVisual.StateInfo>(0);
        __result.Init(
            __instance,
            a_type,
            a_asset.AssetGUID
        );
        return false;
    }
}

/// <summary>
/// Shows a mod's object at once, because there is nothing to load for it.
/// </summary>
[HarmonyPatch(typeof(ActorVisuals), nameof(ActorVisuals.RequestVisual))]
internal static class VisualRequestPatch
{
    /// <summary>
    /// Attaches the visual instead of queueing it.
    /// </summary>
    /// <param name="__instance">The game's visuals.</param>
    /// <param name="a_actorId">The actor to show.</param>
    /// <param name="a_type">Its type.</param>
    /// <param name="a_asset">Which of its looks.</param>
    /// <param name="a_isFreshlyCreated">Whether it was only just placed.</param>
    private static bool Prefix(
        ActorVisuals __instance,
        int a_actorId,
        ActorType a_type,
        AssetReference a_asset,
        bool a_isFreshlyCreated
    )
    {
        if (!Plugin.Assets.HasModel(a_asset))
        {
            return true;
        }

        __instance.AttachVisual(
            a_actorId,
            __instance.GetActorVisual(
                a_type,
                a_asset
            ),
            a_isFreshlyCreated
        );
        return false;
    }
}

/// <summary>
/// Keeps the game from loading a mod's model ahead of time.
/// </summary>
[HarmonyPatch(typeof(ActorVisuals), nameof(ActorVisuals.PrefetchVisual))]
internal static class VisualPrefetchPatch
{
    /// <summary>
    /// Skips models of mods.
    /// </summary>
    /// <param name="a_asset">What would be loaded.</param>
    private static bool Prefix(AssetReference a_asset)
    {
        return !Plugin.Assets.HasModel(a_asset);
    }
}
