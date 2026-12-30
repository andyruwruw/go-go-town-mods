using System;
using Core.Saving;
using Core.States;
using GoGoTownMods.SaveData.Core;
using HarmonyLib;

namespace GoGoTownMods.SaveData.Patches;

/// <summary>
/// Runs whenever the game saves: mods take their changes out before, and put them back after.
///
/// The prefix must not throw, because Harmony would then skip the game's save.
/// </summary>
[HarmonyPatch(typeof(LoadSaveManager), nameof(LoadSaveManager.SaveInternal))]
internal static class SaveInternalPatch
{
    /// <summary>
    /// Has mods take their changes out before the game serializes the world.
    /// </summary>
    /// <param name="__instance">The game's save manager.</param>
    /// <param name="fileName">The file the game is about to save to.</param>
    /// <param name="__state">
    /// The save in progress, for the finalizer. Null when the game is about to refuse the save.
    /// </param>
    private static void Prefix(
        LoadSaveManager __instance,
        string fileName,
        out SaveSession __state
    )
    {
        __state = null;
        try
        {
            __state = Plugin.Service?.BeginSave(
                __instance,
                fileName
            );
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogError($"Preparing a save failed; the game saves without mod data: {ex}");
        }
    }

    /// <summary>
    /// Has mods put their changes back and stores their data, also when the game's method threw.
    /// </summary>
    /// <param name="__instance">The game's save manager.</param>
    /// <param name="__exception">The exception from the game's method, or null when it finished.</param>
    /// <param name="__state">The save the prefix started, or null when there is nothing to finish.</param>
    private static Exception Finalizer(
        LoadSaveManager __instance,
        Exception __exception,
        SaveSession __state
    )
    {
        try
        {
            Plugin.Service?.EndSave(
                __instance,
                __state,
                __exception == null
            );
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogError($"Finishing a save failed: {ex}");
        }

        return __exception;
    }
}

/// <summary>
/// Runs when the game loads a save: reads its mod data before, and checks after whether the town loaded.
/// </summary>
[HarmonyPatch(typeof(GameState_Run_In), nameof(GameState_Run_In.LoadGame))]
internal static class LoadGamePatch
{
    /// <summary>
    /// Reads the save's mod data before the game loads it.
    /// </summary>
    /// <param name="a_slotRef">The slot the game is about to load.</param>
    private static void Prefix(LoadSaveManager.SlotRef a_slotRef)
    {
        try
        {
            Plugin.Service?.BeginLoad(a_slotRef);
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogError($"Reading mod data for a load failed: {ex}");
        }
    }

    /// <summary>
    /// Reports whether the load worked, also when the game's method threw.
    /// </summary>
    /// <param name="__exception">The exception from the game's method, or null when it finished.</param>
    private static Exception Finalizer(Exception __exception)
    {
        Plugin.Service?.Lifecycle.EndLoad(__exception == null);
        return __exception;
    }
}

/// <summary>
/// Runs when the player starts a new town, where mods start with their defaults.
/// </summary>
[HarmonyPatch(typeof(GameState_Run_In), nameof(GameState_Run_In.NewGame))]
internal static class NewGamePatch
{
    /// <summary>
    /// Lets go of the last town's mod data once the game has started the new town.
    /// </summary>
    private static void Postfix()
    {
        Plugin.Service?.Lifecycle.StartWithoutSave(WorldLoadKind.NewGame);
    }
}

/// <summary>
/// Runs when the player joins another player's town, and lets go of the last town's data.
/// </summary>
[HarmonyPatch(typeof(GameState_Run_In), nameof(GameState_Run_In.LoadMultiplayerGame))]
internal static class MultiplayerJoinPatch
{
    /// <summary>
    /// Lets go of the last town's mod data before the join.
    /// </summary>
    private static void Prefix()
    {
        try
        {
            Plugin.Service?.Lifecycle.StartWithoutSave(WorldLoadKind.MultiplayerJoin);
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogError($"Letting go of the last town's mod data failed: {ex}");
        }
    }
}

/// <summary>
/// Runs when the player deletes a save in the menu, and deletes its companion file too.
/// </summary>
[HarmonyPatch(typeof(LoadSaveManager), nameof(LoadSaveManager.Delete))]
internal static class DeleteSavePatch
{
    /// <summary>
    /// Removes the deleted save's mod data.
    /// </summary>
    /// <param name="__instance">The game's save manager.</param>
    /// <param name="a_slotRef">The slot the game just deleted.</param>
    private static void Postfix(
        LoadSaveManager __instance,
        LoadSaveManager.SlotRef a_slotRef
    )
    {
        try
        {
            Plugin.Service?.OnSlotDeleted(
                __instance,
                a_slotRef
            );
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogWarning($"Cleaning up mod data for a deleted save failed: {ex.Message}");
        }
    }
}
