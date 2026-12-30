using System;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Localization.Components;
using HarmonyLib;

namespace GoGoTownMods.CustomPlaceables.Patches;

/// <summary>
/// Lets the game show the names and titles in <see cref="BuildMenu.MenuTexts"/>. Every other part of this mod
/// needs them.
/// </summary>
internal static class MenuTextPatches
{
    /// <summary>
    /// All patches for texts in the order they are applied.
    /// </summary>
    public static readonly Type[] All =
    {
        typeof(MenuTranslationPatch),
        typeof(MenuLabelPatch),
    };
}

/// <summary>
/// Fills in our texts when the game looks one up.
/// </summary>
[HarmonyPatch(typeof(LocalizedString), nameof(LocalizedString.GetTranslation))]
internal static class MenuTranslationPatch
{
    /// <summary>
    /// Fills in one of our texts, and returns false for those to skip the game's lookup.
    /// </summary>
    /// <param name="__instance">The text the game wants to show.</param>
    /// <param name="__result">The text to show, set only when it is ours.</param>
    private static bool Prefix(
        LocalizedString __instance,
        ref string __result
    )
    {
        try
        {
            if (!Plugin.Service.Texts.TryGet(
                __instance,
                out string text
            ))
            {
                return true;
            }

            __result = text;
            return false;
        }
        catch (Exception)
        {
            return true;
        }
    }
}

/// <summary>
/// Writes our texts when the game puts one on a label.
/// </summary>
[HarmonyPatch(typeof(LocalizedTextComponent), nameof(LocalizedTextComponent.Set), new[] { typeof(LocalizedString), typeof(ELocalPlayerId) })]
internal static class MenuLabelPatch
{
    /// <summary>
    /// Writes one of our texts into the label after the game's method.
    /// </summary>
    /// <param name="__instance">The label's component.</param>
    /// <param name="a_text">The text the label was given.</param>
    private static void Postfix(
        LocalizedTextComponent __instance,
        LocalizedString a_text
    )
    {
        try
        {
            if (Plugin.Service.Texts.TryGet(
                a_text,
                out string text
            ) && __instance.Label != null)
            {
                __instance.Label.text = text;
            }
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogError($"Setting a menu text failed: {ex}");
        }
    }
}
