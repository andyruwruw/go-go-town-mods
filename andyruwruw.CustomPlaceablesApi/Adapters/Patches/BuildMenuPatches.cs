using System;
using Core.Actors.Types;
using Core.Categories;
using Core.UI.Inventory;
using Core.UI.Inventory.Modes;
using HarmonyLib;

namespace GoGoTownMods.CustomPlaceables.Patches;

/// <summary>
/// Adds menus of mods to the game's build menu. Items in the game's own menus don't need any of this.
/// </summary>
internal static class BuildMenuPatches
{
    /// <summary>
    /// Every patch here. Without one of them, only props in the game's own menus can be built.
    /// </summary>
    public static readonly Type[] All =
    {
        typeof(MenuCreatePatch),
        typeof(MenuDisplayPatch),
        typeof(MenuItemsPatch),
    };
}

/// <summary>
/// The game is about to make its build menu from its list of menus.
/// </summary>
[HarmonyPatch(typeof(UIV_Inventory), nameof(UIV_Inventory.CreateModes))]
internal static class MenuCreatePatch
{
    /// <summary>
    /// Adds the menus of mods to that list, and their props to the list the game sorts by.
    /// </summary>
    /// <param name="__instance">The build menu.</param>
    private static void Prefix(UIV_Inventory __instance)
    {
        try
        {
            Plugin.Service.Menu.AddTo(__instance);
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogError($"Adding menus to the build menu failed: {ex}");
        }
    }
}

/// <summary>
/// The game decides whether to show a menu.
/// </summary>
[HarmonyPatch(typeof(InventoryCategorySO), nameof(InventoryCategorySO.CanDisplay))]
internal static class MenuDisplayPatch
{
    /// <summary>
    /// Hides menus of mods that have nothing to show.
    /// </summary>
    /// <param name="__instance">The menu.</param>
    /// <param name="__result">Whether it is shown.</param>
    private static void Postfix(
        InventoryCategorySO __instance,
        ref bool __result
    )
    {
        __result = __result && Plugin.Service.Menu.HasItems(__instance);
    }
}

/// <summary>
/// The game decides whether a prop belongs in the open menu.
/// </summary>
[HarmonyPatch(typeof(InventoryMode_Generic_Props), nameof(InventoryMode_Generic_Props.CanAdd))]
internal static class MenuItemsPatch
{
    /// <summary>
    /// Keeps the props of the game and of other menus out of a mod's menu, and the props of a mod's menu out of the
    /// game's.
    /// </summary>
    /// <param name="__instance">The open menu.</param>
    /// <param name="a_data">The prop.</param>
    /// <param name="__result">Whether it belongs there.</param>
    private static bool Prefix(
        InventoryMode_Generic_Props __instance,
        PropActorType a_data,
        ref bool __result
    )
    {
        __result = false;
        return Plugin.Service.Menu.Shows(
            __instance.m_category,
            a_data
        );
    }
}
