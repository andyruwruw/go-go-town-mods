using System;
using Core.UI.GameMenu;
using Core.UI.Menus.Pause;
using HarmonyLib;

namespace GoGoTownMods.SaveData.Patches;

/// <summary>
/// Adds the IMPORT THIS TOWN button to both of the game's pause menus when they open.
/// </summary>
internal static class ImportButtonPatches
{
    /// <summary>
    /// One patch per pause menu.
    /// </summary>
    public static readonly Type[] All = { typeof(PauseMenuPatch), typeof(MultiplayerPauseMenuPatch) };

    /// <summary>
    /// Runs one of the patches and logs an error, so the menu always opens.
    /// </summary>
    /// <param name="add">Adds the button to the menu that opens.</param>
    public static void Try(Action add)
    {
        try
        {
            add();
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogError($"Could not add the IMPORT THIS TOWN button: {ex}");
        }
    }
}

/// <summary>
/// Runs when the pause menu that builds its buttons each time opens, and adds ours.
/// </summary>
[HarmonyPatch(typeof(UIMenu_Pause), nameof(UIMenu_Pause.SetGameMenuButtons))]
internal static class PauseMenuPatch
{
    /// <summary>
    /// Adds the button below the game's own.
    /// </summary>
    /// <param name="a_menu">The part of the menu that holds the buttons.</param>
    private static void Postfix(UIV_GameMenu a_menu)
    {
        ImportButtonPatches.Try(() => Plugin.Sharing?.ImportButton.AddTo(a_menu));
    }
}

/// <summary>
/// Runs when the pause menu with a fixed set of buttons opens, and adds or shows ours.
/// </summary>
[HarmonyPatch(typeof(UIMenu_PauseMP), nameof(UIMenu_PauseMP.OnFocusSetInternal))]
internal static class MultiplayerPauseMenuPatch
{
    /// <summary>
    /// Adds the button above the one for leaving, or shows the one from last time.
    /// </summary>
    /// <param name="__instance">The menu that has just come to the front.</param>
    private static void Postfix(UIMenu_PauseMP __instance)
    {
        ImportButtonPatches.Try(() => Plugin.Sharing?.ImportButton.AddTo(__instance));
    }
}
