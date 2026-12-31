using System;
using Core.Sim.Systems;
using Core.Visuals.Types;
using GoGoTownMods.Shared;
using HarmonyLib;

namespace GoGoTownMods.ConveyorBelts.Patches;

/// <summary>
/// Moves people along with the belts, right after the game has moved them.
/// </summary>
[HarmonyPatch(typeof(MoveSystem), nameof(MoveSystem.DoUpdate))]
internal static class WalkerMovePatch
{
    /// <summary>
    /// Whether an error was logged. This runs for everybody all the time, so one is enough.
    /// </summary>
    private static bool _hasFailed;

    /// <summary>
    /// Adds the belt's movement.
    /// </summary>
    /// <param name="a_actorId">Who the game has moved.</param>
    /// <param name="a_deltaTime">The time that passed for them.</param>
    private static void Postfix(
        int a_actorId,
        float a_deltaTime
    )
    {
        try
        {
            Plugin.Mod?.Town.Walkers.Move(
                a_actorId,
                a_deltaTime
            );
        }
        catch (Exception ex)
        {
            if (!_hasFailed)
            {
                _hasFailed = true;
                ModPlugin.Logger.LogError($"Moving somebody with a conveyor failed: {ex}");
            }
        }
    }
}

/// <summary>
/// Shows people on top of the belts instead of in them.
/// </summary>
[HarmonyPatch(typeof(ActorVisual), nameof(ActorVisual.SetSampledYPos))]
internal static class WalkerHeightPatch
{
    /// <summary>
    /// Whether an error was logged. This runs for everybody all the time, so one is enough.
    /// </summary>
    private static bool _hasFailed;

    /// <summary>
    /// Adds the height of the piece.
    /// </summary>
    /// <param name="__instance">The model that the game has put on the floor.</param>
    /// <param name="__result">Whether it did.</param>
    private static void Postfix(
        ActorVisual __instance,
        bool __result
    )
    {
        try
        {
            if (__result)
            {
                Plugin.Mod?.Town.Walkers.Raise(__instance);
            }
        }
        catch (Exception ex)
        {
            if (!_hasFailed)
            {
                _hasFailed = true;
                ModPlugin.Logger.LogError($"Showing somebody on a conveyor failed: {ex}");
            }
        }
    }
}
