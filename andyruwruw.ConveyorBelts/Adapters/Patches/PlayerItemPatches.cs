using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Actors.Actions;
using Core.Actors.Modules;
using Core.Actors.Modules.Inventories;
using Core.GameLogic;
using Core.Sim.Systems;
using GoGoTownMods.Shared;
using HarmonyLib;

namespace GoGoTownMods.ConveyorBelts.Patches;

/// <summary>
/// Shows the prompts to pick up and to place an item only at pieces where a player can do that.
/// </summary>
[HarmonyPatch(typeof(ActionsModule), nameof(ActionsModule.HasPermissionsForActionDefinition))]
internal static class ItemPromptPatch
{
    /// <summary>
    /// Hides the prompt when there is nothing to do.
    /// </summary>
    /// <param name="a_action">The action.</param>
    /// <param name="a_ownerId">What they would do it with.</param>
    /// <param name="a_agentId">Who would do it.</param>
    /// <param name="__result">Whether the game would show the prompt.</param>
    private static void Postfix(
        ActionsModule.ActionDefinition a_action,
        int a_ownerId,
        int a_agentId,
        ref bool __result
    )
    {
        try
        {
            PlayerItems items = Plugin.Mod?.Town.PlayerItems;
            if (__result && a_action != null && items?.IsFor(
                a_action.GUID,
                a_ownerId
            ) == true)
            {
                __result = items.IsOffered(
                    a_action.GUID,
                    a_agentId,
                    a_ownerId
                );
            }
        }
        catch (Exception ex)
        {
            ModPlugin.Logger.LogError($"Offering an action at a conveyor failed: {ex}");
        }
    }
}

/// <summary>
/// Tells the game whether somebody can pick up or place an item. Its own rules are for real items and storages.
/// </summary>
[HarmonyPatch(
    typeof(LogicSystem),
    nameof(LogicSystem.CanExecute),
    typeof(int),
    typeof(int),
    typeof(int),
    typeof(LogicGroup.VariableGroup)
)]
internal static class ItemCheckPatch
{
    /// <summary>
    /// Returns false when the question was about a piece and is answered here.
    /// </summary>
    /// <param name="a_sourceGUID">The number of the action.</param>
    /// <param name="a_ownerId">What it is for.</param>
    /// <param name="a_agentId">Who would do it.</param>
    /// <param name="__result">Whether they can do it.</param>
    private static bool Prefix(
        int a_sourceGUID,
        int a_ownerId,
        int a_agentId,
        ref bool __result
    )
    {
        try
        {
            PlayerItems items = Plugin.Mod?.Town.PlayerItems;
            if (items?.IsFor(
                a_sourceGUID,
                a_ownerId
            ) != true)
            {
                return true;
            }

            __result = items.CanDo(
                a_sourceGUID,
                a_agentId,
                a_ownerId
            );
            return false;
        }
        catch (Exception ex)
        {
            ModPlugin.Logger.LogError($"Checking an action at a conveyor failed: {ex}");
            return true;
        }
    }
}

/// <summary>
/// Does the action when a player on this computer presses the button.
/// </summary>
[HarmonyPatch(
    typeof(LogicSystem),
    nameof(LogicSystem.Execute),
    typeof(int),
    typeof(int),
    typeof(int),
    typeof(LogicGroup.VariableGroup)
)]
internal static class ItemActionPatch
{
    /// <summary>
    /// Returns false when the action was for a piece. The result is the number of the running logic, and 0 is none.
    /// </summary>
    /// <param name="a_sourceGUID">The number of the action.</param>
    /// <param name="a_owner">What it is for.</param>
    /// <param name="a_agentId">Who does it.</param>
    /// <param name="__result">The number of the running logic.</param>
    private static bool Prefix(
        int a_sourceGUID,
        int a_owner,
        int a_agentId,
        ref int __result
    )
    {
        try
        {
            PlayerItems items = Plugin.Mod?.Town.PlayerItems;
            if (items?.IsFor(
                a_sourceGUID,
                a_owner
            ) != true)
            {
                return true;
            }

            items.Add(
                a_sourceGUID,
                a_agentId,
                a_owner
            );
            __result = 0;
            return false;
        }
        catch (Exception ex)
        {
            ModPlugin.Logger.LogError($"An action at a conveyor failed: {ex}");
            return true;
        }
    }
}

/// <summary>
/// Does the action when the request comes over the network.
/// </summary>
[HarmonyPatch(typeof(PlayerActionSystem), nameof(PlayerActionSystem.TryExecute))]
internal static class ItemRequestPatch
{
    /// <summary>
    /// Returns false when the action was for a piece.
    /// </summary>
    /// <param name="a_playerId">The player.</param>
    /// <param name="a_path">The action, and what it is for.</param>
    /// <param name="__result">Whether they did it.</param>
    private static bool Prefix(
        int a_playerId,
        RuntimeActionPath a_path,
        ref bool __result
    )
    {
        try
        {
            PlayerItems items = Plugin.Mod?.Town.PlayerItems;
            if (a_path == null || items?.IsFor(
                a_path.SourceGUID,
                a_path.OwnerId
            ) != true)
            {
                return true;
            }

            items.Add(
                a_path.SourceGUID,
                a_playerId,
                a_path.OwnerId
            );
            __result = true;
            return false;
        }
        catch (Exception ex)
        {
            ModPlugin.Logger.LogError($"A requested action at a conveyor failed: {ex}");
            return true;
        }
    }
}

/// <summary>
/// Tells the game that pieces have no storage. After a press that does nothing, it looks for one, and fails with an
/// error on anything without an inventory.
/// </summary>
[HarmonyPatch]
internal static class NoStoragePatch
{
    /// <summary>
    /// Returns the methods that find a storage to put items into, and one to take them from.
    /// </summary>
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(
            typeof(InventoryModuleHelper),
            nameof(InventoryModuleHelper.GetInputStorage)
        );
        yield return AccessTools.Method(
            typeof(InventoryModuleHelper),
            nameof(InventoryModuleHelper.GetOutputStorage)
        );
    }

    /// <summary>
    /// Returns false for pieces, with no storage as the result.
    /// </summary>
    /// <param name="a_ownerId">What the game wants the storage of.</param>
    /// <param name="__result">The actor ID of the storage.</param>
    private static bool Prefix(
        int a_ownerId,
        ref int __result
    )
    {
        try
        {
            if (Plugin.Mod?.Town.PlayerItems.IsPiece(a_ownerId) != true)
            {
                return true;
            }

            __result = 0;
            return false;
        }
        catch (Exception ex)
        {
            ModPlugin.Logger.LogError($"Looking for a conveyor's storage failed: {ex}");
            return true;
        }
    }
}
