using System;
using Core.Commands;
using Core.UI.Menus.ManageV2;
using Core.UI.Menus.ManageV2.Custom;
using Core.UI.Menus.ManageV2.Types;
using GoGoTownMods.Shared;
using HarmonyLib;

namespace GoGoTownMods.ConveyorBelts.Patches;

/// <summary>
/// Writes our heading above the items of a piece.
/// </summary>
[HarmonyPatch(typeof(UIV_ManageSectionBase), nameof(UIV_ManageSectionBase.Setup))]
internal static class SlotHeadingPatch
{
    /// <summary>
    /// Replaces the heading the game has just written.
    /// </summary>
    /// <param name="__instance">The part of the menu.</param>
    /// <param name="a_parent">The menu.</param>
    private static void Postfix(
        UIV_ManageSectionBase __instance,
        UIMenu_ManageV2 a_parent
    )
    {
        try
        {
            Plugin.Mod?.Menu.ShowHeading(
                __instance,
                a_parent
            );
        }
        catch (Exception ex)
        {
            ModPlugin.Logger.LogError($"Showing the heading of a conveyor piece failed: {ex}");
        }
    }
}

/// <summary>
/// Writes the side and the item of a slot into its row.
/// </summary>
[HarmonyPatch(typeof(UIV_ManageSection_List_Item), nameof(UIV_ManageSection_List_Item.Refresh))]
internal static class SlotRowPatch
{
    /// <summary>
    /// Replaces what the game has just written.
    /// </summary>
    /// <param name="__instance">The row.</param>
    private static void Postfix(UIV_ManageSection_List_Item __instance)
    {
        try
        {
            Plugin.Mod?.Menu.ShowSlot(__instance);
        }
        catch (Exception ex)
        {
            ModPlugin.Logger.LogError($"Showing an item of a conveyor piece failed: {ex}");
        }
    }
}

/// <summary>
/// Writes the amounts of stackers and splitters into the picker.
/// </summary>
[HarmonyPatch(typeof(UIV_ManageSection_Output), nameof(UIV_ManageSection_Output.BuildData))]
internal static class AmountPickerPatch
{
    /// <summary>
    /// Replaces the choices the game has just written.
    /// </summary>
    /// <param name="__instance">The part of the menu with the picker.</param>
    private static void Postfix(UIV_ManageSection_Output __instance)
    {
        try
        {
            Plugin.Mod?.Menu.ShowAmounts(__instance);
        }
        catch (Exception ex)
        {
            ModPlugin.Logger.LogError($"Showing the amounts of a conveyor piece failed: {ex}");
        }
    }
}

/// <summary>
/// Sets the item of a piece's slot. The game's own code for it throws when an object has item slots but no storage.
///
/// Choices of guests come through here too, on the host's computer.
/// </summary>
[HarmonyPatch(typeof(CommandBase), nameof(CommandBase.Execute))]
internal static class SlotItemPatch
{
    /// <summary>
    /// Returns false when the item was set here, so the game doesn't try it again.
    /// </summary>
    /// <param name="__instance">The command that is about to run.</param>
    /// <param name="__result">Whether the command ran.</param>
    private static bool Prefix(
        CommandBase __instance,
        ref bool __result
    )
    {
        try
        {
            if (Plugin.Mod?.Pieces.TrySetItem(__instance) != true)
            {
                return true;
            }

            __result = true;
            return false;
        }
        catch (Exception ex)
        {
            ModPlugin.Logger.LogError($"Setting an item of a conveyor piece failed: {ex}");
            return true;
        }
    }
}
