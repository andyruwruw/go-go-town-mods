using System;
using Core.Options;
using Core.Options.UI;
using GoGoTownMods.Shared;
using HarmonyLib;

namespace GoGoTownMods.CustomPlaceables.Patches;

/// <summary>
/// The game has filled its options with a page of settings.
/// </summary>
[HarmonyPatch(typeof(UIV_Options), nameof(UIV_Options.SetGroup))]
internal static class SettingsPagePatch
{
    /// <summary>
    /// Arranges this mod's page.
    /// </summary>
    /// <param name="__instance">The game's options.</param>
    /// <param name="a_option">The page.</param>
    private static void Postfix(
        UIV_Options __instance,
        OptionParamGroup a_option
    )
    {
        try
        {
            SettingsSections.Arrange(
                __instance,
                a_option,
                PluginInfo.Guid
            );
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogError($"Arranging the settings failed: {ex}");
        }
    }
}
