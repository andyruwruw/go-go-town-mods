using Core.States;
using HarmonyLib;

namespace GoGoTownMods.ConveyorBelts.Patches;

/// <summary>
/// Stops the belts when the game starts loading a save.
/// </summary>
[HarmonyPatch(typeof(GameState_Run_In), nameof(GameState_Run_In.LoadGame))]
internal static class LoadGamePatch
{
    /// <summary>
    /// Stops the belts of the last town. The next frame removes their objects.
    /// </summary>
    private static void Prefix()
    {
        Plugin.Mod?.Town.Stop();
    }
}

/// <summary>
/// Stops the belts when the player starts a new town.
/// </summary>
[HarmonyPatch(typeof(GameState_Run_In), nameof(GameState_Run_In.NewGame))]
internal static class NewGamePatch
{
    /// <summary>
    /// Stops the belts of the last town. The next frame removes their objects.
    /// </summary>
    private static void Prefix()
    {
        Plugin.Mod?.Town.Stop();
    }
}

/// <summary>
/// Stops the belts when the player joins another player's town.
/// </summary>
[HarmonyPatch(typeof(GameState_Run_In), nameof(GameState_Run_In.LoadMultiplayerGame))]
internal static class LoadMultiplayerGamePatch
{
    /// <summary>
    /// Stops the belts of the last town. The next frame removes their objects.
    /// </summary>
    private static void Prefix()
    {
        Plugin.Mod?.Town.Stop();
    }
}
